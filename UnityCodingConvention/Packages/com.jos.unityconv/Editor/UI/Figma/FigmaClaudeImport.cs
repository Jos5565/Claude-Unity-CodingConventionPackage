using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UnityConv.UI.EditorTools
{
    /// <summary>
    /// Claude가 Unity MCP로 부르는 토큰 없는 Figma 가져오기
    /// 1. Claude가 Figma MCP로 노드를 읽어 폴더에 node.json 저장
    /// 2. Prepare(folder): 렌더 PNG가 필요한 노드 목록 → Claude가 Figma MCP 에셋 받기로 renders/에 저장
    /// 3. Import(folder, parentPath): 기존 가져오기 규칙 그대로 씬에 생성
    /// </summary>
    public static class FigmaClaudeImport
    {
        /// <summary>
        /// 기본 작업 폴더 (프로젝트 Temp, Unity를 닫으면 지워짐)
        /// </summary>
        public static string GetDefaultFolder(string nodeId)
        {
            return Path.Combine(ProjectRoot, "Temp", "UnityConvFigma", FigmaFolderSource.ToFileName(nodeId));
        }

        /// <summary>
        /// 렌더 PNG가 필요한 노드 (저장할 파일 경로 포함), 이미 받은 것은 표시
        /// </summary>
        public static string Prepare(string folder)
        {
            folder = ResolveFolder(folder);
            FigmaNode root = new FigmaFolderSource(folder).GetNodeAsync(null, null).Result;
            List<string> renderNodeIdList = new List<string>();
            List<string> imageRefList = new List<string>();
            FigmaImporter.CollectRequiredAssets(root, renderNodeIdList, imageRefList);

            StringBuilder builder = new StringBuilder();
            builder.AppendLine($"root: {root.Name} ({root.Id}) {root.Bounds.width}x{root.Bounds.height}");
            builder.AppendLine($"renders ({renderNodeIdList.Count}): Figma MCP download_assets(nodeId, png, scale {FigmaSettings.instance.RenderScale}) → 아래 경로");
            foreach (string nodeId in renderNodeIdList)
            {
                string path = Path.Combine(folder, FigmaFolderSource.RenderFolderName, FigmaFolderSource.ToFileName(nodeId) + ".png");
                builder.AppendLine($"  {(File.Exists(path) ? "[있음]" : "[필요]")} {nodeId} → {path}");
            }
            builder.AppendLine($"fills ({imageRefList.Count}): rawImages의 imageHash → {Path.Combine(folder, FigmaFolderSource.FillFolderName)}/<imageRef>.png");
            foreach (string imageRef in imageRefList)
            {
                builder.AppendLine($"  {imageRef}");
            }
            return builder.ToString();
        }

        /// <summary>
        /// parentPath: 씬 오브젝트 경로 (예: "Canvas", "Canvas/PopupGroup"), 비우면 창과 같은 규칙(선택 또는 씬의 Canvas)
        /// </summary>
        public static string Import(string folder, string parentPath)
        {
            folder = ResolveFolder(folder);
            FigmaSettings settings = FigmaSettings.instance;
            RectTransform parent = ResolveParent(parentPath, settings);

            // 폴더 원본은 네트워크 대기가 없어 동기로 끝남
            FigmaImporter importer = new FigmaImporter(new FigmaFolderSource(folder), settings);
            FigmaImporter.Result result = importer.ImportAsync(null, null, parent).GetAwaiter().GetResult();
            if (result.Root != null)
            {
                EditorSceneManager.MarkSceneDirty(result.Root.scene);
            }

            StringBuilder builder = new StringBuilder();
            builder.AppendLine($"root: {(result.Root != null ? GetPath(result.Root.transform) : "없음")}, nodes {result.NodeCount}, new sprites {result.NewSpriteCount}");
            if (result.MissingFontSet.Count > 0)
            {
                builder.AppendLine($"missing fonts: {string.Join(", ", result.MissingFontSet)}");
            }
            foreach (string warning in result.WarningList)
            {
                builder.AppendLine($"warning: {warning}");
            }
            return builder.ToString();
        }

        private static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        private static string ResolveFolder(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                throw new ArgumentException("folder가 비어 있습니다.");
            }
            return Path.IsPathRooted(folder) ? folder : Path.Combine(ProjectRoot, folder);
        }

        private static RectTransform ResolveParent(string parentPath, FigmaSettings settings)
        {
            if (string.IsNullOrWhiteSpace(parentPath))
            {
                return FigmaImporter.ResolveParent(settings.ReferenceResolution);
            }

            GameObject parentObject = GameObject.Find(parentPath);
            if (parentObject == null || !(parentObject.transform is RectTransform rect))
            {
                throw new FigmaException($"씬에서 RectTransform 오브젝트 {parentPath}를 찾지 못했습니다.");
            }
            return rect;
        }

        private static string GetPath(Transform target)
        {
            return target.parent == null ? target.name : $"{GetPath(target.parent)}/{target.name}";
        }
    }
}
