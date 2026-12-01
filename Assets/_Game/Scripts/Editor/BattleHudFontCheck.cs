using System;
using System.IO;
using S.Battle;
using UnityEditor;
using UnityEngine;

public static class BattleHudFontCheck
{
    const string Folder = "Assets/_Game/Res/Font/Common/";
    const string Prefab = "Assets/_Game/Res/UI/Prefabs/Battle_Prefab_ArenaHud.prefab";

    [MenuItem("Tools/Validation/HUD Fonts")]
    public static void Run()
    {
        const string fallbackPath = Folder + "Common_Font_HowsenLiuFangrunBold.ttf";
        var fallback = AssetDatabase.LoadAssetAtPath<Font>(fallbackPath);
        var fallbackImporter = AssetImporter.GetAtPath(fallbackPath) as TrueTypeFontImporter;
        if (!fallback || fallbackImporter == null || !fallbackImporter.includeFontData)
            throw new InvalidDataException("Expected embedded HowsenLiu Fangrun Bold");

        foreach (string weight in new[] { "Regular", "Medium", "SemiBold", "Bold", "ExtraBold" })
        {
            string path = FontPath(weight);
            var importer = AssetImporter.GetAtPath(path) as TrueTypeFontImporter;
            if (importer == null || !importer.includeFontData)
                throw new InvalidDataException($"Expected embedded Baloo 2 {weight} at {path}");
            var names = importer.fontNames;
            var references = importer.fontReferences;
            if (names.Length < 2 || names[1] != fallbackImporter.fontTTFName ||
                references.Length == 0 || references[0] != fallback)
                throw new InvalidDataException($"Expected Fangrun as the first fallback for Baloo 2 {weight}");
        }

        var hud = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab).GetComponent<BattleMenus>();
        var serialized = new SerializedObject(hud);
        if (serialized.FindProperty("localizedFont")?.objectReferenceValue != fallback)
            throw new InvalidDataException("HUD must draw localized runs directly with Fangrun Bold");
        CheckFace("textFont", "Bold", 17, "生命 76 / 100  标准弹 Lv.3");
        CheckFace("headingFont", "Bold", 23, "升级 Lv.3  02:46");
        Debug.Log("HUD FONT PASS: embedded Baloo 2 and Fangrun, HUD bindings, Latin, digits and multilingual glyphs.");

        void CheckFace(string property, string weight, int size, string sample)
        {
            var font = serialized.FindProperty(property)?.objectReferenceValue as Font;
            if (!font || AssetDatabase.GetAssetPath(font) != FontPath(weight))
                throw new InvalidDataException($"HUD {property} must reference Baloo 2 {weight}");

            const string repertoire = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz/:%";
            const string multilingual = "生命裝備経験あカ한글ЯΩ，。";
            fallback.RequestCharactersInTexture(multilingual, size, FontStyle.Normal);
            font.RequestCharactersInTexture(sample + repertoire + multilingual, size, FontStyle.Normal);
            foreach (char c in multilingual)
            {
                if (!fallback.GetCharacterInfo(c, out var expected, size) ||
                    !font.GetCharacterInfo(c, out var actual, size) || actual.glyphWidth <= 0 ||
                    actual.advance != expected.advance || actual.minX != expected.minX ||
                    actual.maxX != expected.maxX || actual.minY != expected.minY || actual.maxY != expected.maxY)
                    throw new InvalidDataException($"HUD glyph {c} does not match Fangrun at {size}px");
            }
            foreach (char c in sample + repertoire)
            {
                if (c == ' ') continue;
                if (!font.GetCharacterInfo(c, out var glyph, size) || glyph.advance <= 0 || glyph.glyphWidth <= 0)
                    throw new InvalidDataException($"Missing {c} on HUD {weight} at {size}px");
            }
            if (!font.GetCharacterInfo(sample[0], out var a, size) ||
                !font.GetCharacterInfo(sample[1], out var b, size) || a.uvBottomLeft == b.uvBottomLeft)
                throw new InvalidDataException($"Chinese glyphs share a missing-character tile on {weight}");
        }
    }

    static string FontPath(string weight) => Folder + $"Common_Font_Baloo2{weight}.ttf";
}
