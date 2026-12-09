#!/usr/bin/env python3
"""本地化校验的边界：拓展包纳入键/格式检查、与 eng 相同的疑似漏译、白名单。只用临时目录。"""
from __future__ import annotations

import json
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import validate_hextech_content as validation

LANGUAGES = ("zhs", "eng", "esp", "spa", "jpn", "kor", "ptb", "rus", "tha", "fra", "ara")


def write_tables(root: Path, table: str, per_language: dict[str, dict[str, str]]) -> None:
    for language in LANGUAGES:
        directory = root / language
        directory.mkdir(parents=True, exist_ok=True)
        entries = per_language.get(language, per_language["eng"])
        (directory / table).write_text(json.dumps(entries, ensure_ascii=False), encoding="utf-8")


class UntranslatedValueTests(unittest.TestCase):
    def test_markup_is_stripped_before_counting_latin_letters(self):
        self.assertEqual(
            validation.strip_localization_markup("[gold]{Cards:plural:{IfUpgraded:show:a|b}|cards}[/gold]x").strip(),
            "x",
        )
        # 只剩占位符/数字/少于 4 个拉丁字母时不算漏译。
        self.assertFalse(validation.looks_untranslated("[blue]{Damage}[/blue] HP", "[blue]{Damage}[/blue] HP"))
        self.assertFalse(validation.looks_untranslated("Hextech+", "Hextech"))
        self.assertTrue(validation.looks_untranslated("Enable mod", "Enable mod"))
        self.assertFalse(validation.looks_untranslated("Activar mod", "Enable mod"))
        self.assertFalse(validation.looks_untranslated("Enable mod", None))

    def test_main_pack_reports_errors_and_honours_allowlist(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            write_tables(root, "relics.json", {
                "eng": {"A.title": "Omega", "B.title": "Enable mod", "C.title": "Slow"},
                "zhs": {"A.title": "欧米伽", "B.title": "启用模组", "C.title": "缓慢"},
                "esp": {"A.title": "Omega", "B.title": "Enable mod", "C.title": "Lentitud"},
            })
            allowlist = {
                (validation.MOD_ID, "esp", "relics.json", "A.title"): "same word",
                (validation.MOD_ID, "esp", "relics.json", "C.title"): "stale",
            }
            errors: list[str] = []
            validation.validate_untranslated_values(errors, root, validation.MOD_ID, allowlist)
            # jpn/kor/... 默认抄了 eng，也都要报；esp 的 A 被白名单豁免，C 已翻译所以白名单条目过期。
            self.assertTrue(any("esp/relics.json:B.title" in error for error in errors))
            self.assertFalse(any("esp/relics.json:A.title" in error for error in errors))
            self.assertTrue(any("tha/relics.json:A.title" in error for error in errors))
            self.assertTrue(any("stale entry" in error and "esp/relics.json/C.title" in error for error in errors))
            self.assertFalse(any("zhs/" in error for error in errors))

    def test_allowlist_requires_reason_and_rejects_duplicates(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "allow.json"
            entry = {"pack": validation.MOD_ID, "language": "tha", "table": "powers.json", "key": "X.title", "reason": "fallback"}
            path.write_text(json.dumps({"entries": [entry, dict(entry), dict(entry, key="Y.title", reason=" ")]}), encoding="utf-8")
            errors: list[str] = []
            allowlist = validation.load_untranslated_allowlist(errors, path)
            self.assertEqual(set(allowlist), {(validation.MOD_ID, "tha", "powers.json", "X.title")})
            self.assertTrue(any("duplicate entry" in error for error in errors))
            self.assertTrue(any("needs pack, language, table, key and reason" in error for error in errors))

    def test_repository_allowlist_entries_all_have_reasons(self):
        errors: list[str] = []
        allowlist = validation.load_untranslated_allowlist(errors)
        self.assertEqual(errors, [])
        self.assertTrue(allowlist)
        self.assertTrue(all(pack == validation.MOD_ID for pack, *_ in allowlist))


class UnifiedLocalizationTests(unittest.TestCase):
    def test_arabic_placeholders_are_checked_against_the_current_effect(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            key = "HAND_OF_BARON_RUNE.description"
            write_tables(root, "relics.json", {
                "eng": {key: "[blue]{DamageReductionPercent}%[/blue] less damage"},
                "zhs": {key: "受到伤害减少[blue]{DamageReductionPercent}%[/blue]"},
                "ara": {key: "تقلّص [blue]{Shrink}[/blue]"},
            })
            errors: list[str] = []
            validation.validate_localization_format_parity(errors, root)
            self.assertEqual(len(errors), 1)
            self.assertIn(f"ara/relics.json:{key}", errors[0])
            self.assertIn("DamageReductionPercent", errors[0])

    def test_bundled_resources_share_the_runtime_localization_root(self):
        for language_dir in validation.LOCALIZATION.iterdir():
            if not language_dir.is_dir():
                continue
            with self.subTest(language=language_dir.name):
                relics = json.loads((language_dir / "relics.json").read_text(encoding="utf-8"))
                self.assertIn("STARLIGHT_SPARKLE_RUNE.title", relics)
                self.assertIn("ABYSSAL_CONTRACT_RUNE.description", relics)
                events = json.loads((language_dir / "events.json").read_text(encoding="utf-8"))
                self.assertIn("MIRACLE_EVENT.title", events)


if __name__ == "__main__":
    unittest.main()
