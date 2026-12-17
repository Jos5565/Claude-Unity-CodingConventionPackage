using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UnityConv.UI.EditorTools
{
    /// <summary>
    /// 만든 UI의 깨짐 점검 (Claude가 Unity MCP execute_code로 부르고, 결과는 한 줄에 문제 하나인 문자열)
    /// CheckStructure: 프리팹, 씬의 레이아웃 구조 (편집 모드)
    /// CheckScreen: 지금 보이는 UI의 텍스트 넘침, 겹침 (데이터가 채워진 플레이 모드)
    /// SweepToggles: 토글을 하나씩 바꿔 보며 CheckScreen (누를 때만 생기는 깨짐)
    /// Click: EventSystem 레이캐스트로 실제 클릭 (다른 오브젝트가 가로채는지)
    /// </summary>
    public static class UIAudit
    {
        private const float Tolerance = 1f;
        private const float IconMaxSize = 48f;
        private const char EllipsisChar = '…';

        [MenuItem("Tools/UnityConv/UI 점검 (구조)")]
        private static void CheckStructureFromMenu()
        {
            Debug.Log("[UIAudit] 구조 점검\n" + CheckStructure("Assets"));
        }

        [MenuItem("Tools/UnityConv/UI 점검 (지금 화면)")]
        private static void CheckScreenFromMenu()
        {
            Debug.Log("[UIAudit] 화면 점검\n" + CheckScreen(null));
        }

        /// <summary>
        /// 폴더 안 프리팹과 열린 씬의 레이아웃 구조 문제. 데이터 없이 원인을 찾는다
        /// </summary>
        public static string CheckStructure(string assetFolder)
        {
            List<string> issueList = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { assetFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith("Packages/"))
                {
                    continue;
                }
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                {
                    CheckStructureOf(prefab.transform, path, issueList);
                }
            }
            foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                CheckStructureOf(root.transform, "scene", issueList);
            }
            return BuildReport(issueList);
        }

        /// <summary>
        /// 보이는 UI 점검, rootPath(하이어라키 경로)가 비면 모든 Canvas
        /// </summary>
        public static string CheckScreen(string rootPath)
        {
            List<string> issueList = new List<string>();
            foreach (Transform root in FindRoots(rootPath))
            {
                CheckScreenOf(root, issueList);
            }
            return BuildReport(issueList);
        }

        /// <summary>
        /// 토글(ButtonToggle Toggle 모드, Toggle)을 하나씩 켜거나 끄고 새로 생긴 문제만 보고, 끝나면 원래대로
        /// 데이터를 다시 요청하는 토글은 응답이 다음 프레임에 오므로 그 결과는 CheckScreen으로 따로 본다
        /// </summary>
        public static string SweepToggles(string rootPath)
        {
            if (!Application.isPlaying)
            {
                return "플레이 모드에서 실행";
            }
            List<string> issueList = new List<string>();
            foreach (Transform root in FindRoots(rootPath))
            {
                HashSet<string> baseSet = new HashSet<string>(CollectScreenIssues(root));
                foreach (Selectable toggle in root.GetComponentsInChildren<Selectable>(false))
                {
                    if (!toggle.IsInteractable() || !TryGetIsOn(toggle, out bool wasOn))
                    {
                        continue;
                    }
                    List<KeyValuePair<Selectable, bool>> savedList = SaveGroup(toggle);
                    SetIsOn(toggle, !wasOn);
                    Rebuild(root);
                    foreach (string issue in CollectScreenIssues(root))
                    {
                        if (!baseSet.Contains(issue))
                        {
                            issueList.Add($"[{GetPath(toggle.transform)} → {!wasOn}] {issue}");
                        }
                    }
                    foreach (KeyValuePair<Selectable, bool> saved in savedList)
                    {
                        SetIsOn(saved.Key, saved.Value);
                    }
                    Rebuild(root);
                }
            }
            return BuildReport(issueList);
        }

        /// <summary>
        /// 대상 가운데를 EventSystem으로 실제 클릭. 다른 오브젝트가 클릭을 가로채면 클릭하지 않고 그 오브젝트를 알려 준다
        /// </summary>
        public static string Click(string targetPath)
        {
            if (!Application.isPlaying || EventSystem.current == null)
            {
                return "플레이 모드, EventSystem 필요";
            }
            GameObject target = FindByPath(targetPath);
            if (target == null || !target.activeInHierarchy)
            {
                return $"대상 없음 또는 꺼짐: {targetPath}";
            }
            RectTransform targetRect = target.transform as RectTransform;
            Canvas canvas = target.GetComponentInParent<Canvas>();
            Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(eventCamera, targetRect.TransformPoint(targetRect.rect.center));

            PointerEventData pointer = new PointerEventData(EventSystem.current) { position = screenPoint, button = PointerEventData.InputButton.Left };
            List<RaycastResult> resultList = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, resultList);
            if (resultList.Count == 0)
            {
                return $"레이캐스트에 맞는 것 없음 (raycastTarget 꺼짐?): {targetPath}";
            }
            GameObject hit = resultList[0].gameObject;
            GameObject handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit);
            if (handler == null || (handler != target && !handler.transform.IsChildOf(target.transform) && !target.transform.IsChildOf(handler.transform)))
            {
                return $"가로챔: {GetPath(hit.transform)} (클릭 받는 곳 {(handler != null ? GetPath(handler.transform) : "없음")})";
            }
            pointer.pointerPressRaycast = resultList[0];
            pointer.pointerCurrentRaycast = resultList[0];
            pointer.pressPosition = screenPoint;
            pointer.pointerPress = handler;
            ExecuteEvents.Execute(handler, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(handler, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(handler, pointer, ExecuteEvents.pointerClickHandler);
            return $"클릭: {GetPath(handler.transform)}";
        }

        private static void CheckStructureOf(Transform root, string owner, List<string> issueList)
        {
            foreach (ContentSizeFitter fitter in root.GetComponentsInChildren<ContentSizeFitter>(true))
            {
                HorizontalOrVerticalLayoutGroup parentLayout = fitter.transform.parent != null ? fitter.transform.parent.GetComponent<HorizontalOrVerticalLayoutGroup>() : null;
                if (parentLayout == null)
                {
                    continue;
                }
                bool isHorizontal = parentLayout is HorizontalLayoutGroup;
                ContentSizeFitter.FitMode fitMode = isHorizontal ? fitter.horizontalFit : fitter.verticalFit;
                if (fitMode == ContentSizeFitter.FitMode.Unconstrained)
                {
                    continue;
                }
                bool isControlled = isHorizontal ? parentLayout.childControlWidth : parentLayout.childControlHeight;
                string reason = isControlled ? "부모가 이미 크기를 정함, Fitter 지우기" : "부모가 크기를 다시 재지 않아 내용이 바뀌면 겹침. 부모 childControl 켜고 Fitter 지우기";
                issueList.Add($"{owner} {GetPath(fitter.transform)}: 레이아웃 그룹 아래 ContentSizeFitter ({reason})");
            }
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.overflowMode == TextOverflowModes.Ellipsis && text.font != null && !text.font.HasCharacter(EllipsisChar, true, true))
                {
                    issueList.Add($"{owner} {GetPath(text.transform)}: Ellipsis인데 폰트에 … 없음 (Truncate로)");
                }
            }
            foreach (Selectable selectable in root.GetComponentsInChildren<Selectable>(true))
            {
                if (selectable.transition == Selectable.Transition.ColorTint && selectable.targetGraphic is TMP_Text)
                {
                    issueList.Add($"{owner} {GetPath(selectable.transform)}: 버튼 색 전환 대상이 텍스트라 코드의 글자 색을 덮음 (투명 Image를 대상으로)");
                }
            }
        }

        private static void CheckScreenOf(Transform root, List<string> issueList)
        {
            issueList.AddRange(CollectScreenIssues(root));
        }

        private static List<string> CollectScreenIssues(Transform root)
        {
            List<string> issueList = new List<string>();
            Canvas.ForceUpdateCanvases();
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(false))
            {
                if (!text.isActiveAndEnabled || string.IsNullOrEmpty(text.text))
                {
                    continue;
                }
                CheckText(text, issueList);
            }
            foreach (HorizontalOrVerticalLayoutGroup layout in root.GetComponentsInChildren<HorizontalOrVerticalLayoutGroup>(false))
            {
                CheckOverlap(layout, issueList);
            }
            foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(false))
            {
                Rect rect = graphic.rectTransform.rect;
                bool hasContent = graphic is TMP_Text text ? !string.IsNullOrEmpty(text.text) : graphic is Image image && image.sprite != null;
                if (graphic.isActiveAndEnabled && hasContent && (rect.width < Tolerance || rect.height < Tolerance))
                {
                    issueList.Add($"{GetPath(graphic.transform)}: 크기 0 {rect.size} (레이아웃이 크기를 못 받음)");
                }
            }
            return issueList;
        }

        private static void CheckText(TMP_Text text, List<string> issueList)
        {
            text.ForceMeshUpdate();
            Rect rect = text.rectTransform.rect;
            bool isNoWrap = text.textWrappingMode == TextWrappingModes.NoWrap;
            Vector2 preferred = text.GetPreferredValues(text.text, isNoWrap ? float.PositiveInfinity : rect.width, float.PositiveInfinity);
            string label = $"{GetPath(text.transform)} \"{Shorten(text.text)}\"";
            if (isNoWrap && preferred.x > rect.width + Tolerance)
            {
                issueList.Add($"{label}: 가로 넘침 {preferred.x:0} > {rect.width:0} ({text.overflowMode})");
            }
            if (preferred.y > rect.height + Tolerance * 2)
            {
                issueList.Add($"{label}: 세로 넘침 {preferred.y:0} > {rect.height:0} (줄 {text.textInfo.lineCount})");
            }
            foreach (char letter in text.text)
            {
                if (letter > ' ' && text.font != null && !text.font.HasCharacter(letter, true, true))
                {
                    issueList.Add($"{label}: 폰트에 없는 글자 '{letter}'");
                    break;
                }
            }
            RectTransform parentRect = text.rectTransform.parent as RectTransform;
            if (parentRect == null || text.textInfo.characterCount == 0)
            {
                return;
            }
            Bounds bounds = text.textBounds;
            Vector3 boundsMin = text.rectTransform.TransformPoint(bounds.min);
            Vector3 boundsMax = text.rectTransform.TransformPoint(bounds.max);
            Vector3[] cornerList = new Vector3[4];
            parentRect.GetWorldCorners(cornerList);
            float scale = Mathf.Max(text.rectTransform.lossyScale.x, 0.0001f);
            if ((cornerList[0].x - boundsMin.x) / scale > Tolerance * 2 || (boundsMax.x - cornerList[2].x) / scale > Tolerance * 2)
            {
                issueList.Add($"{label}: 글자가 부모 {parentRect.name} 밖으로 나감");
            }
            foreach (Transform sibling in parentRect)
            {
                Image icon = sibling.GetComponent<Image>();
                if (icon == null || !icon.isActiveAndEnabled || sibling == text.transform || icon.sprite == null)
                {
                    continue;
                }
                Rect iconRect = icon.rectTransform.rect;
                if (iconRect.width > IconMaxSize || iconRect.height > IconMaxSize)
                {
                    continue;
                }
                Vector3[] iconCornerList = new Vector3[4];
                icon.rectTransform.GetWorldCorners(iconCornerList);
                bool isOverlapX = boundsMin.x < iconCornerList[2].x - Tolerance && boundsMax.x > iconCornerList[0].x + Tolerance;
                bool isOverlapY = boundsMin.y < iconCornerList[1].y - Tolerance && boundsMax.y > iconCornerList[0].y + Tolerance;
                if (isOverlapX && isOverlapY)
                {
                    issueList.Add($"{label}: 아이콘 {sibling.name}과 겹침");
                }
            }
        }

        private static void CheckOverlap(HorizontalOrVerticalLayoutGroup layout, List<string> issueList)
        {
            bool isHorizontal = layout is HorizontalLayoutGroup;
            RectTransform previous = null;
            Vector3[] previousCornerList = new Vector3[4];
            Vector3[] cornerList = new Vector3[4];
            foreach (Transform child in layout.transform)
            {
                RectTransform childRect = child as RectTransform;
                if (childRect == null || !child.gameObject.activeSelf)
                {
                    continue;
                }
                LayoutElement element = child.GetComponent<LayoutElement>();
                if (element != null && element.ignoreLayout)
                {
                    continue;
                }
                childRect.GetWorldCorners(cornerList);
                if (previous != null)
                {
                    float scale = Mathf.Max(isHorizontal ? layout.transform.lossyScale.x : layout.transform.lossyScale.y, 0.0001f);
                    float overlap = isHorizontal ? previousCornerList[2].x - cornerList[0].x : cornerList[1].y - previousCornerList[0].y;
                    bool isReverse = layout.reverseArrangement;
                    if (!isReverse && overlap / scale > Tolerance)
                    {
                        issueList.Add($"{GetPath(layout.transform)}: {previous.name}와 {child.name}이 {overlap / scale:0}px 겹침");
                    }
                }
                previous = childRect;
                System.Array.Copy(cornerList, previousCornerList, 4);
            }
        }

        private static bool TryGetIsOn(Selectable selectable, out bool isOn)
        {
            if (selectable is ButtonToggle buttonToggle && buttonToggle.isToggle)
            {
                isOn = buttonToggle.isOn;
                return true;
            }
            if (selectable is Toggle toggle)
            {
                isOn = toggle.isOn;
                return true;
            }
            isOn = false;
            return false;
        }

        private static void SetIsOn(Selectable selectable, bool isOn)
        {
            if (selectable is ButtonToggle buttonToggle)
            {
                buttonToggle.isOn = isOn;
            }
            else if (selectable is Toggle toggle)
            {
                toggle.isOn = isOn;
            }
        }

        // 그룹 토글은 하나를 켜면 다른 것이 꺼지므로 같은 부모의 토글 상태를 같이 저장
        private static List<KeyValuePair<Selectable, bool>> SaveGroup(Selectable toggle)
        {
            List<KeyValuePair<Selectable, bool>> savedList = new List<KeyValuePair<Selectable, bool>>();
            Transform scope = toggle.transform.parent != null ? toggle.transform.parent : toggle.transform;
            foreach (Selectable sibling in scope.GetComponentsInChildren<Selectable>(false))
            {
                if (TryGetIsOn(sibling, out bool isOn))
                {
                    savedList.Add(new KeyValuePair<Selectable, bool>(sibling, isOn));
                }
            }
            // 켜져 있던 것을 마지막에 되돌려 그룹이 원래 선택으로 끝나게
            savedList.Sort((a, b) => a.Value.CompareTo(b.Value));
            return savedList;
        }

        private static void Rebuild(Transform root)
        {
            Canvas.ForceUpdateCanvases();
            if (root is RectTransform rootRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(rootRect);
            }
            Canvas.ForceUpdateCanvases();
        }

        private static List<Transform> FindRoots(string rootPath)
        {
            List<Transform> rootList = new List<Transform>();
            if (!string.IsNullOrEmpty(rootPath))
            {
                GameObject found = FindByPath(rootPath);
                if (found != null)
                {
                    rootList.Add(found.transform);
                }
                return rootList;
            }
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (canvas.isRootCanvas)
                {
                    rootList.Add(canvas.transform);
                }
            }
            return rootList;
        }

        // 비활성 오브젝트도 찾음 (GameObject.Find는 꺼진 것을 못 찾음)
        private static GameObject FindByPath(string path)
        {
            string[] partList = path.Split('/');
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).GetRootGameObjects())
                {
                    if (root.name != partList[0])
                    {
                        continue;
                    }
                    Transform current = root.transform;
                    for (int j = 1; j < partList.Length && current != null; j++)
                    {
                        current = current.Find(partList[j]);
                    }
                    if (current != null)
                    {
                        return current.gameObject;
                    }
                }
            }
            return null;
        }

        private static string GetPath(Transform target)
        {
            StringBuilder builder = new StringBuilder(target.name);
            Transform current = target.parent;
            while (current != null)
            {
                builder.Insert(0, current.name + "/");
                current = current.parent;
            }
            return builder.ToString();
        }

        private static string Shorten(string value)
        {
            string oneLine = value.Replace("\n", "\\n");
            return oneLine.Length > 24 ? oneLine.Substring(0, 24) + "…" : oneLine;
        }

        private static string BuildReport(List<string> issueList)
        {
            List<string> uniqueList = new List<string>(new HashSet<string>(issueList));
            uniqueList.Sort();
            return $"문제 {uniqueList.Count}건\n" + string.Join("\n", uniqueList);
        }
    }
}
