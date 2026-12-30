using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// One budget for small models (decor, props, antiques...) and the atlas they bake into. Every model in the list gets a square tile of the same size, and
    /// all of them share one material. The list is the tile map: its order is the tile number, so a new model goes at the
    /// end, and one that is taken out keeps its row with the model cleared. Baking never touches the originals; it writes
    /// textures, meshes and the material into the output folder and fills in <see cref="baked"/>.
    /// Bake from this asset's inspector, or every atlas at once from Dream Movers/아틀라스 다시 굽기. Steps: Docs/AddingContent.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Art/Atlas Group (아틀라스 묶음)", fileName = "DMAtlasGroup_New")]
    public class DMAtlasGroup : ScriptableObject
    {
        public string displayName = "새 묶음";

        [Header("예산")]
        [Tooltip("모델 하나가 받는 칸의 한 변 (픽셀). 2의 거듭제곱: 128, 256, 512, 1024.")]
        public int tileSize = 512;
        [Tooltip("아틀라스 한 변의 최대 크기 (픽셀). 모델이 적으면 더 작게 만들어요. 칸이 모자라면 점검이 알려 줘요.")]
        public int largestAtlas = 4096;
        [Tooltip("모델 하나(안의 메시를 모두 더한 것)의 삼각형 수 상한. 넘으면 점검이 알려 줘요.")]
        [Min(1)] public int mostTriangles = 2000;

        [Header("텍스처")]
        [Tooltip("칸 가장자리에 둘 여백 (픽셀). 멀리서 볼 때 옆 칸 색이 번지지 않게 가장자리 색을 늘여 채워요.")]
        [Min(0)] public int gutter = 8;
        [Tooltip("켜면 노멀 아틀라스도 만들어요. 작은 모델은 꺼도 거의 안 보여요.")]
        public bool normals;
        [Tooltip("켜면 금속·매끈함 아틀라스를 따로 만들어요 (금속 부품용). 끄면 매끈함은 색 텍스처의 알파에 넣고, 금속은 아래 값 하나를 써요.")]
        public bool metalMap;
        [Tooltip("금속·매끈함 아틀라스를 끈 때 모든 모델에 쓰는 금속 값.")]
        [Range(0f, 1f)] public float metallic;
        [Tooltip("매끈함에 곱하는 값.")]
        [Range(0f, 1f)] public float smoothness = 1f;

        [Header("결과")]
        [Tooltip("구운 텍스처, 머티리얼, 메시가 들어갈 폴더 (Assets/...). 비우면 이 에셋 옆에 에셋 이름으로 폴더를 만들어요.")]
        public string outputFolder = "";
        [Tooltip("굽고 나서 원본 메시를 구운 메시로 바꿔 끼울 프리팹이 있는 폴더들 (Assets/...).")]
        public List<string> prefabFolders = new List<string>();
        [Tooltip("상점·치장·도감 화면에 쓸 아이콘 사진의 한 변 (픽셀). 0이면 찍지 않아요.")]
        [Min(0)] public int iconPixels = 256;

        [Header("칸 배정표 (순서 = 칸 번호, 새 모델은 맨 끝에)")]
        public List<DMAtlasEntry> entries = new List<DMAtlasEntry>();

        [Header("구운 결과 (굽기가 채워요)")]
        public Material material;
        public List<DMAtlasBakedMesh> baked = new List<DMAtlasBakedMesh>();
        public List<DMAtlasIcon> icons = new List<DMAtlasIcon>();
    }

    /// <summary>One model and its own textures, as they came from Tripo.</summary>
    [System.Serializable]
    public class DMAtlasEntry
    {
        [Tooltip("구운 메시 파일 이름에 쓰여요. 묶음 안에서 겹치지 않게.")]
        public string name = "";
        [Tooltip("원본 모델 (FBX). 안의 메시가 모두 이 칸을 같이 써요. 뺄 때는 이것만 비우고 줄은 남겨요.")]
        public GameObject model;
        [Tooltip("색 (PNG 또는 JPG).")]
        public Texture2D color;
        [Tooltip("금속(R)·매끈함(A). 비우면 금속 0, 매끈함 1.")]
        public Texture2D metalSmooth;
        [Tooltip("노멀. 비우면 평평하게.")]
        public Texture2D normal;

        public bool IsEmpty => model == null;
    }

    /// <summary>The picture of one model for the screens, by its entry's name.</summary>
    [System.Serializable]
    public class DMAtlasIcon
    {
        public string name;
        public Texture2D picture;
    }

    /// <summary>An original mesh and the copy whose UVs point into the atlas.</summary>
    [System.Serializable]
    public class DMAtlasBakedMesh
    {
        public Mesh source;
        public Mesh baked;
    }
}
