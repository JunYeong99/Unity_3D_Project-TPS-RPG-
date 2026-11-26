#if UNITY_EDITOR
using UnityEditor;

// === Script Overview ===
// 담당 기능: Assets/4.Sprite/UI 폴더에 들어온 이미지를 자동으로 Sprite 타입으로 임포트합니다.
// 사용 이유: UI 이미지를 넣을 때마다 Texture Type을 수동으로 바꾸는 작업을 없애기 위해 사용했습니다.
// 핵심 동작: 해당 폴더의 텍스처가 임포트될 때 Sprite(2D and UI) 단일 스프라이트로 설정합니다.
// 연결 구조: PlayerStatusHUD(ammo_icon_white), TutorialControlsUI(tutorial_controls)
// =======================

public class UiSpriteImportPostprocessor : AssetPostprocessor
{
    private const string UiSpriteFolder = "Assets/4.Sprite/UI/";

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(UiSpriteFolder, System.StringComparison.OrdinalIgnoreCase)) return;

        TextureImporter importer = (TextureImporter)assetImporter;
        if (importer.textureType == TextureImporterType.Sprite) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
    }
}
#endif
