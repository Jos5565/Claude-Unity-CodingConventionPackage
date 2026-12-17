using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace UnityConv.UI.EditorTools
{
    /// <summary>
    /// Figma 노드를 uGUI 오브젝트로 만듦
    /// 프레임 → RectTransform(제약 → 앵커), 칠/모서리/테두리 → Image 또는 RoundImage, 텍스트 → TMP,
    /// 벡터, 아이콘, 이미지 칠 도형 → PNG로 렌더해 Sprite로 저장 (같은 이미지는 해시로 재사용)
    /// </summary>
    internal sealed class FigmaImporter
    {
        public sealed class Result
        {
            public GameObject Root;
            public int NodeCount;
            public int NewSpriteCount;
            public readonly List<string> WarningList = new List<string>();
            public readonly SortedSet<string> MissingFontSet = new SortedSet<string>();
        }

        private const string ProgressTitle = "Figma 가져오기";
        private const string HashSeparator = "_";
        private const int HashLength = 8;

        private readonly IFigmaSource source;
        private readonly FigmaSettings settings;
        private readonly Dictionary<string, FigmaNode> rasterNodeMap = new Dictionary<string, FigmaNode>();
        private readonly Dictionary<string, Sprite> renderSpriteMap = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Sprite> imageFillSpriteMap = new Dictionary<string, Sprite>();
        private Dictionary<string, string> hashPathMap;
        private Result result;
        private int effectCount;
        private int rotationCount;
        private int gradientCount;
        private int failedRenderCount;
        private bool isFontMissing;

        public FigmaImporter(IFigmaSource source, FigmaSettings settings)
        {
            this.source = source;
            this.settings = settings;
        }

        /// <summary>
        /// 노드를 받아 parent 아래에 만들고 Undo 등록. 실패하면 FigmaException
        /// </summary>
        public async Task<Result> ImportAsync(FigmaLink link, RectTransform parent)
        {
            return await ImportAsync(link.FileKey, link.NodeId, parent);
        }

        public async Task<Result> ImportAsync(string fileKey, string nodeId, RectTransform parent)
        {
            result = new Result();
            try
            {
                ShowProgress("노드 정보 받는 중", 0.05f);
                FigmaNode root = await source.GetNodeAsync(fileKey, nodeId);

                HashSet<string> imageRefSet = new HashSet<string>();
                CollectAssets(root, imageRefSet);

                await LoadRenderSpritesAsync(fileKey);
                await LoadImageFillSpritesAsync(fileKey, imageRefSet);

                ShowProgress("오브젝트 만드는 중", 0.95f);
                result.Root = Build(root, parent);
                AddSummaryWarnings();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            return result;
        }

        /// <summary>
        /// 렌더 PNG가 필요한 노드 ID와 이미지 칠 imageRef (Claude가 폴더를 준비할 때 사용)
        /// </summary>
        public static void CollectRequiredAssets(FigmaNode root, List<string> renderNodeIdList, List<string> imageRefList)
        {
            FigmaImporter importer = new FigmaImporter(null, null) { result = new Result() };
            HashSet<string> imageRefSet = new HashSet<string>();
            importer.CollectAssets(root, imageRefSet);
            foreach (KeyValuePair<string, FigmaNode> pair in importer.rasterNodeMap)
            {
                // 선(높이 0)은 획 두께만큼 렌더 영역이 있음
                if (pair.Value.Visible && pair.Value.RenderBounds.width > 0f && pair.Value.RenderBounds.height > 0f)
                {
                    renderNodeIdList.Add(pair.Key);
                }
            }
            imageRefList.AddRange(imageRefSet);
        }

        #region Target

        /// <summary>
        /// 가져올 위치: 선택한 오브젝트가 Canvas 안이면 그 아래, 아니면 씬의 Canvas (없으면 생성)
        /// </summary>
        public static RectTransform ResolveParent(Vector2 referenceResolution)
        {
            GameObject selected = Selection.activeGameObject;
            if (selected != null && selected.scene.IsValid() && selected.transform is RectTransform selectedRect && selected.GetComponentInParent<Canvas>() != null)
            {
                return selectedRect;
            }

            Canvas canvas = FindSceneCanvas();
            if (canvas == null)
            {
                GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvasObject.layer = LayerMask.NameToLayer("UI");
                canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = referenceResolution;
                scaler.matchWidthOrHeight = 0.5f;
                Undo.RegisterCreatedObjectUndo(canvasObject, "Create Canvas");

                if (Object.FindAnyObjectByType<EventSystem>() == null)
                {
                    Debug.LogWarning("[UnityConv] 씬에 EventSystem이 없어 클릭이 동작하지 않습니다. GameObject > UI > Event System으로 추가하세요.");
                }
            }
            return (RectTransform)canvas.transform;
        }

        /// <summary>
        /// 가져올 위치 설명 (창 표시용)
        /// </summary>
        public static string DescribeTarget()
        {
            GameObject selected = Selection.activeGameObject;
            if (selected != null && selected.scene.IsValid() && selected.transform is RectTransform && selected.GetComponentInParent<Canvas>() != null)
            {
                return $"선택한 오브젝트 아래: {selected.name}";
            }
            Canvas canvas = FindSceneCanvas();
            return canvas != null ? $"씬의 Canvas 아래: {canvas.name}" : "Canvas를 새로 만들어 그 아래";
        }

        private static Canvas FindSceneCanvas()
        {
            // FindObjectsByType 오버로드가 Unity 6 마이너 버전마다 달라 활성 씬 루트에서 찾음
            List<Canvas> canvasList = new List<Canvas>();
            foreach (GameObject rootObject in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (rootObject.activeInHierarchy)
                {
                    canvasList.AddRange(rootObject.GetComponentsInChildren<Canvas>());
                }
            }

            Canvas fallback = null;
            foreach (Canvas canvas in canvasList)
            {
                if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace)
                {
                    continue;
                }
                // 규칙상 씬의 Canvas 이름은 Canvas
                if (canvas.name == "Canvas")
                {
                    return canvas;
                }
                if (fallback == null)
                {
                    fallback = canvas;
                }
            }
            return fallback;
        }

        #endregion

        #region Assets

        private void CollectAssets(FigmaNode node, HashSet<string> imageRefSet)
        {
            if (ShouldRasterize(node))
            {
                rasterNodeMap[node.Id] = node;
                return;
            }

            if (!node.IsText)
            {
                FigmaPaint imageFill = FigmaNode.GetTopPaint(node.FillList, "IMAGE");
                if (imageFill != null && !string.IsNullOrEmpty(imageFill.ImageRef))
                {
                    imageRefSet.Add(imageFill.ImageRef);
                }
            }

            foreach (FigmaNode child in node.ChildList)
            {
                CollectAssets(child, imageRefSet);
            }
        }

        /// <summary>
        /// uGUI 컴포넌트로 표현하기 어려운 노드는 Figma가 렌더한 PNG로 받음
        /// </summary>
        private static bool ShouldRasterize(FigmaNode node)
        {
            if (node.IsText)
            {
                return false;
            }
            if (node.IsVector)
            {
                return true;
            }
            if (node.Type == "ELLIPSE")
            {
                return !IsSimpleCircle(node);
            }
            if (!node.HasChildren)
            {
                return FigmaNode.GetTopPaint(node.FillList, "IMAGE") != null
                    || FigmaNode.HasGradient(node.FillList)
                    || FigmaNode.HasGradient(node.StrokeList)
                    || Mathf.Abs(node.Rotation) > 0.01f;
            }
            // 버튼처럼 자기 배경이 있는 프레임은 배경은 컴포넌트로, 안의 아이콘만 이미지로
            return node.IsVectorGroup() && !HasOwnPaint(node);
        }

        private static bool HasOwnPaint(FigmaNode node)
        {
            foreach (FigmaPaint paint in node.FillList)
            {
                if (paint.Visible)
                {
                    return true;
                }
            }
            if (node.StrokeWeight <= 0f)
            {
                return false;
            }
            foreach (FigmaPaint paint in node.StrokeList)
            {
                if (paint.Visible)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsSimpleCircle(FigmaNode node)
        {
            return Mathf.Abs(node.Bounds.width - node.Bounds.height) < 0.5f
                && FigmaNode.GetTopPaint(node.FillList, "IMAGE") == null
                && !FigmaNode.HasGradient(node.FillList)
                && !FigmaNode.HasGradient(node.StrokeList);
        }

        private async Task LoadRenderSpritesAsync(string fileKey)
        {
            if (rasterNodeMap.Count == 0)
            {
                return;
            }

            ShowProgress($"이미지 렌더 요청 ({rasterNodeMap.Count}개)", 0.15f);
            List<string> nodeIdList = new List<string>(rasterNodeMap.Keys);
            Dictionary<string, string> urlMap = await source.GetRenderLocationsAsync(fileKey, nodeIdList, settings.RenderScale);

            Dictionary<string, string> pathMap = new Dictionary<string, string>();
            int index = 0;
            foreach (string nodeId in nodeIdList)
            {
                index++;
                FigmaNode node = rasterNodeMap[nodeId];
                if (!urlMap.TryGetValue(nodeId, out string url))
                {
                    // 숨긴 노드, 크기 0 노드는 Figma가 렌더하지 않음
                    if (node.Visible && node.RenderBounds.width > 0f && node.RenderBounds.height > 0f)
                    {
                        failedRenderCount++;
                    }
                    continue;
                }

                ShowProgress($"이미지 받는 중 {index}/{nodeIdList.Count}: {node.Name}", 0.2f + 0.6f * index / nodeIdList.Count);
                byte[] bytes = await source.LoadAsync(url);
                pathMap[nodeId] = SaveSprite(bytes, node.Name);
            }

            foreach (KeyValuePair<string, string> pair in pathMap)
            {
                renderSpriteMap[pair.Key] = LoadSprite(pair.Value);
            }
        }

        private async Task LoadImageFillSpritesAsync(string fileKey, HashSet<string> imageRefSet)
        {
            if (imageRefSet.Count == 0)
            {
                return;
            }

            ShowProgress("이미지 칠 받는 중", 0.85f);
            Dictionary<string, string> urlMap = await source.GetImageFillLocationsAsync(fileKey);
            foreach (string imageRef in imageRefSet)
            {
                if (!urlMap.TryGetValue(imageRef, out string url))
                {
                    failedRenderCount++;
                    continue;
                }
                byte[] bytes = await source.LoadAsync(url);
                imageFillSpriteMap[imageRef] = LoadSprite(SaveSprite(bytes, "Image"));
            }
        }

        /// <summary>
        /// 같은 내용의 PNG가 폴더에 있으면 그 경로, 없으면 새로 저장
        /// </summary>
        private string SaveSprite(byte[] bytes, string nodeName)
        {
            string folder = settings.SpriteFolder;
            if (!folder.StartsWith("Assets/") && folder != "Assets")
            {
                throw new FigmaException($"Sprite 폴더는 Assets 아래여야 합니다: {folder}");
            }

            if (hashPathMap == null)
            {
                hashPathMap = BuildHashIndex(folder);
            }

            string hash = ComputeHash(bytes);
            if (hashPathMap.TryGetValue(hash, out string existingPath) && File.Exists(existingPath))
            {
                return existingPath;
            }

            Directory.CreateDirectory(folder);
            string path = $"{folder}/{SanitizeFileName(nodeName)}{HashSeparator}{hash}.png";
            File.WriteAllBytes(path, bytes);
            hashPathMap[hash] = path;
            result.NewSpriteCount++;

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.spritePixelsPerUnit = 100f * settings.RenderScale;
                importer.SaveAndReimport();
            }
            return path;
        }

        private static Sprite LoadSprite(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning($"[UnityConv] Sprite로 읽지 못했습니다: {path} (Texture Type을 Sprite로 바꾸세요)");
            }
            return sprite;
        }

        private static Dictionary<string, string> BuildHashIndex(string folder)
        {
            Dictionary<string, string> map = new Dictionary<string, string>();
            if (!Directory.Exists(folder))
            {
                return map;
            }
            foreach (string file in Directory.GetFiles(folder, "*.png", SearchOption.AllDirectories))
            {
                string fileName = Path.GetFileNameWithoutExtension(file);
                int separator = fileName.LastIndexOf(HashSeparator, StringComparison.Ordinal);
                if (separator >= 0 && fileName.Length - separator - 1 == HashLength)
                {
                    map[fileName.Substring(separator + 1)] = file.Replace('\\', '/');
                }
            }
            return map;
        }

        private static string ComputeHash(byte[] bytes)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] hash = md5.ComputeHash(bytes);
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < HashLength / 2; i++)
                {
                    builder.Append(hash[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        #endregion

        #region Build

        private GameObject Build(FigmaNode root, RectTransform parent)
        {
            GameObject go = CreateNode(root, parent, null);
            PlaceRoot((RectTransform)go.transform, root, parent);
            Undo.RegisterCreatedObjectUndo(go, $"Import Figma {root.Name}");
            return go;
        }

        private GameObject CreateNode(FigmaNode node, RectTransform parent, FigmaNode parentNode)
        {
            GameObject go = new GameObject(SanitizeName(node), typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            result.NodeCount++;

            bool isRaster = rasterNodeMap.ContainsKey(node.Id);
            if (parentNode != null)
            {
                Place(rect, node, isRaster ? node.RenderBounds : node.Bounds, parentNode);
            }

            if (isRaster)
            {
                AddRaster(go, node);
            }
            else if (node.IsText)
            {
                AddText(go, node);
            }
            else
            {
                AddShape(go, node);
                foreach (FigmaNode child in node.ChildList)
                {
                    CreateNode(child, rect, node);
                }
                AddSideBorders(go, node);
                AddClip(go, node);
            }

            if (!isRaster)
            {
                if (node.HasEffect) effectCount++;
                if (Mathf.Abs(node.Rotation) > 0.01f) rotationCount++;
                ApplyOpacity(go, node);
            }

            if (!node.Visible)
            {
                go.SetActive(false);
            }
            return go;
        }

        /// <summary>
        /// 부모 크기와 같으면 꽉 채움, 아니면 가운데 (팝업 등)
        /// </summary>
        private void PlaceRoot(RectTransform rect, FigmaNode root, RectTransform parent)
        {
            Vector2 size = root.Bounds.size;
            Vector2 parentSize = parent.GetComponent<CanvasScaler>() != null ? settings.ReferenceResolution : parent.rect.size;
            rect.pivot = new Vector2(0.5f, 0.5f);

            if (Mathf.Abs(size.x - parentSize.x) < 1f && Mathf.Abs(size.y - parentSize.y) < 1f)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                return;
            }

            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
        }

        /// <summary>
        /// Figma 제약(LEFT, RIGHT, CENTER, LEFT_RIGHT, SCALE)을 앵커로, 위치는 부모 프레임 기준 그대로
        /// </summary>
        private static void Place(RectTransform rect, FigmaNode node, Rect bounds, FigmaNode parentNode)
        {
            Rect parentBounds = parentNode.Bounds;
            float parentWidth = parentBounds.width;
            float parentHeight = parentBounds.height;

            // Unity는 아래가 0, Figma는 위가 0
            float left = bounds.x - parentBounds.x;
            float right = left + bounds.width;
            float top = parentHeight - (bounds.y - parentBounds.y);
            float bottom = top - bounds.height;

            string horizontal = node.ConstraintHorizontal;
            string vertical = node.ConstraintVertical;
            bool isAutoLayoutChild = parentNode.LayoutMode != "NONE" && node.LayoutPositioning != "ABSOLUTE";
            if (isAutoLayoutChild && node.LayoutSizingHorizontal == "FILL")
            {
                horizontal = "LEFT_RIGHT";
            }
            if (isAutoLayoutChild && node.LayoutSizingVertical == "FILL")
            {
                vertical = "TOP_BOTTOM";
            }

            Vector2 anchorX = GetAnchorRange(horizontal, "LEFT", "RIGHT", "LEFT_RIGHT", left, right, parentWidth);
            Vector2 anchorY = GetAnchorRange(vertical, "BOTTOM", "TOP", "TOP_BOTTOM", bottom, top, parentHeight);

            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchorMin = new Vector2(anchorX.x, anchorY.x);
            rect.anchorMax = new Vector2(anchorX.y, anchorY.y);
            rect.offsetMin = new Vector2(left - anchorX.x * parentWidth, bottom - anchorY.x * parentHeight);
            rect.offsetMax = new Vector2(right - anchorX.y * parentWidth, top - anchorY.y * parentHeight);
        }

        private static Vector2 GetAnchorRange(string constraint, string minName, string maxName, string stretchName, float min, float max, float size)
        {
            if (constraint == maxName) return new Vector2(1f, 1f);
            if (constraint == stretchName) return new Vector2(0f, 1f);
            if (constraint == "CENTER") return new Vector2(0.5f, 0.5f);
            if (constraint == "SCALE" && size > 0f) return new Vector2(min / size, max / size);
            return Vector2.zero; // minName
        }

        private void AddRaster(GameObject go, FigmaNode node)
        {
            Image image = go.AddComponent<Image>();
            image.raycastTarget = false;
            if (renderSpriteMap.TryGetValue(node.Id, out Sprite sprite) && sprite != null)
            {
                image.sprite = sprite;
            }
            else
            {
                // 렌더되지 않은 노드는 투명하게 자리만 둠
                image.color = Color.clear;
            }
        }

        private void AddShape(GameObject go, FigmaNode node)
        {
            FigmaPaint solidFill = FigmaNode.GetTopPaint(node.FillList, "SOLID");
            FigmaPaint imageFill = FigmaNode.GetTopPaint(node.FillList, "IMAGE");
            FigmaPaint gradientFill = null;
            if (solidFill == null && FigmaNode.HasGradient(node.FillList))
            {
                gradientFill = node.FillList.Find(paint => paint.Visible && paint.IsGradient);
                gradientCount++;
            }

            FigmaPaint stroke = FigmaNode.GetTopPaint(node.StrokeList, "SOLID");
            bool hasUniformStroke = stroke != null && node.StrokeWeight > 0f && !node.HasSideStrokes;

            Sprite sprite = null;
            if (imageFill != null && imageFill.ImageRef != null)
            {
                imageFillSpriteMap.TryGetValue(imageFill.ImageRef, out sprite);
            }

            Color? fillColor = null;
            if (sprite != null) fillColor = imageFill.Color;
            else if (solidFill != null) fillColor = solidFill.Color;
            else if (gradientFill != null) fillColor = gradientFill.Color;

            if (fillColor == null && !hasUniformStroke)
            {
                return;
            }

            bool isEllipse = node.Type == "ELLIPSE";
            if (node.CornerRadius > 0.01f || hasUniformStroke || isEllipse)
            {
                RoundImage roundImage = go.AddComponent<RoundImage>();
                roundImage.sprite = sprite;
                roundImage.color = fillColor ?? new Color(stroke.Color.r, stroke.Color.g, stroke.Color.b, 0f);
                roundImage.round = isEllipse ? Mathf.Min(node.Bounds.width, node.Bounds.height) * 0.5f : node.CornerRadius;
                if (hasUniformStroke)
                {
                    roundImage.borderWidth = node.StrokeWeight;
                    roundImage.borderColor = stroke.Color;
                }
                return;
            }

            Image image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = fillColor.Value;
        }

        /// <summary>
        /// 변마다 두께가 다른 테두리(표 행 아래 선 등)는 변별 선 오브젝트로
        /// </summary>
        private static void AddSideBorders(GameObject go, FigmaNode node)
        {
            FigmaPaint stroke = FigmaNode.GetTopPaint(node.StrokeList, "SOLID");
            if (!node.HasSideStrokes || stroke == null)
            {
                return;
            }

            Vector4 weights = node.SideStrokeWeights;
            if (weights.x > 0f) CreateBorder(go, "BorderTop", stroke.Color, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -weights.x), Vector2.zero);
            if (weights.y > 0f) CreateBorder(go, "BorderRight", stroke.Color, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-weights.y, 0f), Vector2.zero);
            if (weights.z > 0f) CreateBorder(go, "BorderBottom", stroke.Color, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, weights.z));
            if (weights.w > 0f) CreateBorder(go, "BorderLeft", stroke.Color, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(weights.w, 0f));
        }

        private static void CreateBorder(GameObject parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject border = new GameObject(name, typeof(RectTransform));
            border.layer = parent.layer;
            RectTransform rect = (RectTransform)border.transform;
            rect.SetParent(parent.transform, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            Image image = border.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        /// <summary>
        /// Clip content 프레임 중 자식이 실제로 밖으로 나가는 것만 RectMask2D (불필요한 마스크로 배칭이 깨지지 않게)
        /// </summary>
        private static void AddClip(GameObject go, FigmaNode node)
        {
            if (!node.ClipsContent)
            {
                return;
            }
            Rect bounds = node.Bounds;
            foreach (FigmaNode child in node.ChildList)
            {
                Rect childBounds = child.Bounds;
                if (child.Visible && (childBounds.xMin < bounds.xMin - 0.5f || childBounds.yMin < bounds.yMin - 0.5f
                    || childBounds.xMax > bounds.xMax + 0.5f || childBounds.yMax > bounds.yMax + 0.5f))
                {
                    go.AddComponent<RectMask2D>();
                    return;
                }
            }
        }

        private static void ApplyOpacity(GameObject go, FigmaNode node)
        {
            if (node.Opacity >= 0.999f)
            {
                return;
            }
            if (node.HasChildren)
            {
                go.AddComponent<CanvasGroup>().alpha = node.Opacity;
                return;
            }
            Graphic graphic = go.GetComponent<Graphic>();
            if (graphic != null)
            {
                Color color = graphic.color;
                color.a *= node.Opacity;
                graphic.color = color;
            }
        }

        private void AddText(GameObject go, FigmaNode node)
        {
            Dictionary<string, object> style = node.GetDominantStyle(out List<FigmaPaint> fillList);
            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();

            string family = style.GetString("fontFamily", string.Empty);
            string fontStyle = style.GetString("fontStyle", "Regular");
            string fontName = $"{family} {fontStyle}".Trim();
            float fontSize = style.GetFloat("fontSize", 14f);

            TMP_FontAsset font = settings.FindFont(fontName);
            FontStyles styles = FontStyles.Normal;
            if (font == null)
            {
                result.MissingFontSet.Add(fontName);
                font = settings.GetFallbackFont();
                // 매핑이 없으면 굵기만 근사
                if (style.GetFloat("fontWeight", 400f) >= 600f)
                {
                    styles |= FontStyles.Bold;
                }
            }
            if (font != null)
            {
                text.font = font;
            }
            else
            {
                isFontMissing = true;
            }

            string decoration = style.GetString("textDecoration");
            if (decoration == "UNDERLINE") styles |= FontStyles.Underline;
            if (decoration == "STRIKETHROUGH") styles |= FontStyles.Strikethrough;
            if (style.GetBool("italic")) styles |= FontStyles.Italic;
            text.fontStyle = styles;

            text.richText = false;
            text.text = ApplyTextCase(node.Characters ?? string.Empty, style.GetString("textCase"));
            text.fontSize = fontSize;
            text.enableAutoSizing = false;
            text.raycastTarget = false;
            text.margin = Vector4.zero;
            text.overflowMode = TextOverflowModes.Overflow;

            FigmaPaint fill = FigmaNode.GetTopPaint(fillList, "SOLID") ?? fillList.Find(paint => paint.Visible && paint.IsGradient);
            text.color = fill != null ? fill.Color : Color.white;

            float lineHeight = style.GetFloat("lineHeightPx", fontSize * 1.2f);
            bool isSingleLine = node.Bounds.height < lineHeight * 1.5f;

            switch (style.GetString("textAlignHorizontal"))
            {
                case "CENTER": text.horizontalAlignment = HorizontalAlignmentOptions.Center; break;
                case "RIGHT": text.horizontalAlignment = HorizontalAlignmentOptions.Right; break;
                case "JUSTIFIED": text.horizontalAlignment = HorizontalAlignmentOptions.Justified; break;
                default: text.horizontalAlignment = HorizontalAlignmentOptions.Left; break;
            }

            // 한 줄은 Figma가 줄 높이 가운데에 그리므로 Middle이 가장 가까움
            string alignVertical = style.GetString("textAlignVertical");
            if (isSingleLine || alignVertical == "CENTER") text.verticalAlignment = VerticalAlignmentOptions.Middle;
            else if (alignVertical == "BOTTOM") text.verticalAlignment = VerticalAlignmentOptions.Bottom;
            else text.verticalAlignment = VerticalAlignmentOptions.Top;

            bool isAutoWidth = node.Style.GetString("textAutoResize") == "WIDTH_AND_HEIGHT";
            text.textWrappingMode = isSingleLine || isAutoWidth ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;

            // TMP 간격 단위는 em의 1/100
            text.characterSpacing = style.GetFloat("letterSpacing") / fontSize * 100f;
            if (font != null && !isSingleLine && font.faceInfo.pointSize > 0f)
            {
                float naturalLineHeight = font.faceInfo.lineHeight / font.faceInfo.pointSize * fontSize;
                text.lineSpacing = (lineHeight - naturalLineHeight) / fontSize * 100f;
            }
        }

        private static string ApplyTextCase(string text, string textCase)
        {
            switch (textCase)
            {
                case "UPPER": return text.ToUpperInvariant();
                case "LOWER": return text.ToLowerInvariant();
                case "TITLE": return System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(text);
                default: return text;
            }
        }

        #endregion

        #region Utility

        private void AddSummaryWarnings()
        {
            if (isFontMissing)
            {
                result.WarningList.Add("TMP 폰트가 없어 텍스트가 보이지 않을 수 있습니다. 설정의 기본 폰트나 폰트 매핑을 지정하거나 TMP Essential Resources를 가져오세요.");
            }
            if (result.MissingFontSet.Count > 0)
            {
                result.WarningList.Add($"매핑되지 않은 폰트 {result.MissingFontSet.Count}개는 기본 폰트로 만들었습니다: {string.Join(", ", result.MissingFontSet)}");
            }
            if (effectCount > 0)
            {
                result.WarningList.Add($"그림자, 블러 효과 {effectCount}개는 가져오지 않았습니다.");
            }
            if (rotationCount > 0)
            {
                result.WarningList.Add($"회전된 프레임, 텍스트 {rotationCount}개는 회전 없이 만들었습니다.");
            }
            if (gradientCount > 0)
            {
                result.WarningList.Add($"그라디언트 칠 {gradientCount}개는 첫 색으로 근사했습니다.");
            }
            if (failedRenderCount > 0)
            {
                result.WarningList.Add($"이미지 {failedRenderCount}개를 받지 못해 투명하게 두었습니다.");
            }
        }

        private static string SanitizeName(FigmaNode node)
        {
            string name = node.Name.Replace('/', '-').Replace('\n', ' ').Trim();
            return name.Length > 0 ? name : node.Type;
        }

        private static string SanitizeFileName(string name)
        {
            StringBuilder builder = new StringBuilder();
            foreach (char c in name)
            {
                if (char.IsLetterOrDigit(c) || c == '-')
                {
                    builder.Append(c);
                }
                else if (builder.Length > 0 && builder[builder.Length - 1] != '-')
                {
                    builder.Append('-');
                }
            }
            string fileName = builder.ToString().Trim('-');
            if (fileName.Length > 40)
            {
                fileName = fileName.Substring(0, 40).TrimEnd('-');
            }
            return fileName.Length > 0 ? fileName : "Image";
        }

        private static void ShowProgress(string info, float progress)
        {
            EditorUtility.DisplayProgressBar(ProgressTitle, info, progress);
        }

        #endregion
    }
}
