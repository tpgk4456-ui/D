using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using EyesOnTheLight.Story;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class DialogueScriptSyncTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void EveryEnglishLineHintAndSpeakerMatchesTheScript(int scene)
        {
            string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string scriptPath = Path.GetFullPath(Path.Combine(project, "../story/dialogue_script_en.md"));
            if (!File.Exists(scriptPath)) Assert.Ignore("Dialogue script is not present: " + scriptPath);
            string script = File.ReadAllText(scriptPath);
            string section = Regex.Match(script, @"(?ms)^## Scene " + scene + @"\..*?(?=^## Scene |\z)").Value;
            Assert.That(section, Is.Not.Empty);
            var data = DialogueDatabase.Parse(File.ReadAllText(Path.Combine(project,
                "Assets/_Project/Resources/Dialogue/en/S" + scene + ".json")));
            var korean = DialogueDatabase.Parse(File.ReadAllText(Path.Combine(project,
                "Assets/_Project/Resources/Dialogue/ko/S" + scene + ".json")));
            var expectedLines = new HashSet<string>();
            var expectedHints = new HashSet<string>();
            foreach (string row in section.Split('\n').Where(r => r.StartsWith("| ")))
            {
                var cells = row.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                if (Regex.IsMatch(cells[0], @"^S[012]_\d+$"))
                {
                    Assert.That(expectedLines.Add(cells[0]), Is.True, "Duplicate script ID");
                    var line = data.GetLine(cells[0]);
                    Assert.That(line.Text, Is.EqualTo(cells[2]), line.Id);
                    Assert.That(line.Mode, Is.EqualTo(korean.GetLine(line.Id).Mode), line.Id);
                    Assert.That(line.Speaker, Is.EqualTo(korean.GetLine(line.Id).Speaker), line.Id);
                    Assert.That(line.Speaker == "narration" ? "Narrator" : data.GetSpeaker(line.Speaker).Name,
                        Is.EqualTo(cells[1]), line.Id);
                }
                else if (Regex.IsMatch(cells[0], @"^(T\d+[a-z]?(?:-\d+)?|INFO-galilee)$"))
                {
                    Assert.That(expectedHints.Add(cells[0]), Is.True, "Duplicate hint ID");
                    var hint = data.GetHint(cells[0]);
                    string text = cells[1].Replace("**", "");
                    Match desktop = Regex.Match(text, @" \(Desktop: ([^)]+)\)$");
                    Assert.That(hint.Text, Is.EqualTo(desktop.Success ? text.Substring(0, desktop.Index) : text), hint.Id);
                    Assert.That(hint.Desktop, Is.EqualTo(desktop.Groups[1].Value), hint.Id);
                    Assert.That(hint.Icon, Is.EqualTo(korean.GetHint(hint.Id).Icon), hint.Id);
                }
            }
            Assert.That(data.Lines.Keys, Is.EquivalentTo(expectedLines));
            Assert.That(data.Hints.Keys, Is.EquivalentTo(expectedHints));
            Assert.That(data.Lines.Keys, Is.EquivalentTo(korean.Lines.Keys));
            Assert.That(data.Hints.Keys, Is.EquivalentTo(korean.Hints.Keys));
            foreach (var person in data.Speakers)
                Assert.That(person.Value.Color, Is.EqualTo(korean.GetSpeaker(person.Key).Color));
        }

        [Test]
        public void StringTablesHaveIdenticalNonemptyKeysAndFormatArguments()
        {
            string folder = Path.Combine(Application.dataPath, "_Project/Resources/Strings");
            var en = DialogueDatabase.ParseStrings(File.ReadAllText(Path.Combine(folder, "en.json")));
            var ko = DialogueDatabase.ParseStrings(File.ReadAllText(Path.Combine(folder, "ko.json")));
            Assert.That(en.Keys, Is.EquivalentTo(ko.Keys));
            Assert.That(en.Count, Is.GreaterThanOrEqualTo(50));
            foreach (var entry in en)
            {
                string[] arguments = Regex.Matches(entry.Value, @"\{\d+\}").Cast<Match>().Select(m => m.Value).ToArray();
                Assert.That(Regex.Matches(ko[entry.Key], @"\{\d+\}").Cast<Match>().Select(m => m.Value),
                    Is.EquivalentTo(arguments), entry.Key);
            }
        }

        [Test]
        public void UiTranslationsMatchTheApprovedEnglishScriptTable()
        {
            string scriptPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../../story/dialogue_script_en.md"));
            if (!File.Exists(scriptPath)) Assert.Ignore("Dialogue script is not present: " + scriptPath);
            var en = DialogueDatabase.ParseStrings(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/Strings/en.json")));
            var ko = DialogueDatabase.ParseStrings(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/Strings/ko.json")));
            string section = File.ReadAllText(scriptPath).Split(new[] { "## Scene 3 / UI strings" }, StringSplitOptions.None)[1];
            int count = 0;
            foreach (string row in section.Split('\n').Where(r => r.StartsWith("| ")))
            {
                var cells = row.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                if (cells[0] == "Key") continue;
                string[] keys = cells[0].Split('/').Select(c => c.Trim()).ToArray();
                string[] english = cells[1].Split('/').Select(c => c.Trim()).ToArray();
                string[] korean = cells[2].Split('/').Select(c => c.Trim()).ToArray();
                for (int i = 0; i < keys.Length; i++)
                {
                    Assert.That(en[keys[i]], Is.EqualTo(keys.Length == 1 ? cells[1] : english[i]), keys[i]);
                    Assert.That(ko[keys[i]], Is.EqualTo(keys.Length == 1 ? cells[2] : korean[i]), keys[i]);
                    count++;
                }
            }
            Assert.That(count, Is.EqualTo(10));
        }

        [Test]
        public void EveryS1LineHintAndSpeakerMatchesTheScript() => CheckScene(1, 27, 5);

        [Test]
        public void EveryS2LineHintAndSpeakerMatchesTheScript() => CheckScene(2, 17, 11);

        private static void CheckScene(int scene, int lineCount, int hintCount)
        {
            string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string scriptPath = Path.GetFullPath(Path.Combine(project, "../story/dialogue_script.md"));
            if (!File.Exists(scriptPath)) Assert.Ignore("Dialogue script is not present: " + scriptPath);
            string script = File.ReadAllText(scriptPath);
            string section = Regex.Match(script, @"(?ms)^# Scene " + scene + @"\..*?(?=^# Scene |^## 분량)").Value;
            Assert.That(section, Is.Not.Empty);
            var data = DialogueDatabase.Parse(File.ReadAllText(Path.Combine(project,
                "Assets/_Project/Resources/Dialogue/ko/S" + scene + ".json")));
            var names = new Dictionary<string, string>
            {
                ["베드로"] = "peter", ["안드레"] = "andrew", ["야고보"] = "james",
                ["예수님"] = "jesus", ["내레이션"] = "narration", ["안드레 · 야고보"] = "both",
                ["안드레 (배에서)"] = "andrew", ["야고보 (배에서)"] = "james"
            };
            var expectedLines = new HashSet<string>();
            var expectedHints = new HashSet<string>();
            foreach (string row in section.Split('\n'))
            {
                string[] cells = row.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                if (Regex.IsMatch(cells[0], @"^S" + scene + @"_\d+$"))
                {
                    string id = cells[0];
                    expectedLines.Add(id);
                    var line = data.GetLine(id);
                    Assert.That(line.Text, Is.EqualTo(cells[cells.Length - 1].Replace("{왼쪽/오른쪽}", "{side}")), id);
                    Assert.That(line.Speaker, Is.EqualTo(names[cells[cells.Length - 2]]), id);
                    string mode = row.Contains("[자동]") || (scene == 1 && cells.Length == 4) ? "bark" : "dialogue";
                    Assert.That(line.Mode, Is.EqualTo(mode), id);
                }
                Match inline = Regex.Match(row, @"\[자동\] (S2_\d+) 베드로");
                if (inline.Success)
                {
                    string id = inline.Groups[1].Value;
                    expectedLines.Add(id);
                    Assert.That(data.GetLine(id).Text, Is.EqualTo(cells[2]), id);
                    Assert.That(data.GetLine(id).Speaker, Is.EqualTo("peter"), id);
                    Assert.That(data.GetLine(id).Mode, Is.EqualTo("bark"), id);
                }
                Match hintId = Regex.Match(row, @"\b(T\d+[a-z]?)\b");
                Match text = Regex.Match(row, "\"([^\"]+)\"");
                if (!hintId.Success || !text.Success || !expectedHints.Add(hintId.Groups[1].Value)) continue;
                var hint = data.GetHint(hintId.Groups[1].Value);
                Assert.That(hint.Text, Is.EqualTo(text.Groups[1].Value.Replace("**", "")), hint.Id);
                Assert.That(hint.Desktop, Is.EqualTo(Regex.Match(row, @"\(데스크톱: ([^)]+)\)").Groups[1].Value), hint.Id);
            }
            Assert.That(data.Lines.Keys, Is.EquivalentTo(expectedLines));
            Assert.That(data.Hints.Keys, Is.EquivalentTo(expectedHints));
            Assert.That(data.Lines.Count, Is.EqualTo(lineCount));
            Assert.That(data.Hints.Count, Is.EqualTo(hintCount));
            Assert.That(data.GetSpeaker("narration").Name, Is.Empty);
            Assert.That(data.GetSpeaker("andrew").Name, Is.EqualTo(scene == 2 ? "안드레 (배에서)" : "안드레"));
            Assert.That(data.GetSpeaker("james").Name, Is.EqualTo(scene == 2 ? "야고보 (배에서)" : "야고보"));
            if (scene == 1) Assert.That(data.GetSpeaker("both").Name, Is.EqualTo("안드레 · 야고보"));
            foreach (var person in data.Speakers.Where(p => p.Key != "both" && p.Key != "narration"))
            {
                string name = person.Value.Name.Replace(" (배에서)", "");
                var color = Regex.Match(script, @"(?m)^\| " + Regex.Escape(name) + @"[^\r\n]+?`([0-9A-F]{6})`");
                Assert.That(color.Success, Is.True, person.Key);
                Assert.That(person.Value.Color, Is.EqualTo("#" + color.Groups[1].Value), person.Key);
            }
        }

        [Test]
        public void EveryS0TableLineLookAroundHintAndSpeakerMatchesTheScript()
        {
            string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string scriptPath = Path.GetFullPath(Path.Combine(project, "../story/dialogue_script.md"));
            if (!File.Exists(scriptPath)) Assert.Ignore("Dialogue script is not present: " + scriptPath);
            string script = File.ReadAllText(scriptPath);
            string s0 = Regex.Match(script, @"(?ms)^# Scene 0\..*?(?=^# Scene 1\.)").Value;
            Assert.That(s0, Is.Not.Empty, "Could not locate Scene 0 in dialogue_script.md");
            var data = DialogueDatabase.Parse(File.ReadAllText(Path.Combine(project, "Assets/_Project/Resources/Dialogue/ko/S0.json")));
            var speakers = new Dictionary<string, string>
            {
                ["베드로"] = "peter", ["안드레"] = "andrew", ["야고보"] = "james", ["요한"] = "john",
                ["마태"] = "matthew", ["예수님"] = "jesus", ["내레이션"] = "narration"
            };
            var expected = new HashSet<string>();
            foreach (string row in s0.Split('\n'))
            {
                string[] cells = row.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                if (!Regex.IsMatch(cells[0], @"^S0_\d+$")) continue;
                string id = cells[0];
                expected.Add(id);
                Assert.That(data.TryGetLine(id, out DialogueLine line), Is.True, "Missing " + id);
                Assert.That(line.Text, Is.EqualTo(cells[cells.Length - 1]), id);
                Assert.That(line.Speaker, Is.EqualTo(speakers[cells[cells.Length - 2]]), id);
                Assert.That(line.Mode, Is.EqualTo(cells.Length == 4 ? "bark" : "dialogue"), id);
            }
            foreach (var place in new Dictionary<string, string> { ["언덕 위"] = "S0_30", ["산길"] = "S0_31", ["물가"] = "S0_32" })
            {
                Match row = Regex.Match(s0, @"(?m)^\| " + Regex.Escape(place.Key) + @" \|[^|]+\| \*\*(.+?)\*\* (.+?) \|\r?$");
                Assert.That(row.Success, Is.True, "Missing look-around table row " + place.Key);
                expected.Add(place.Value);
                DialogueLine line = data.GetLine(place.Value);
                Assert.That(line.Text, Is.EqualTo(row.Groups[2].Value), place.Value);
                Assert.That(line.Speaker, Is.EqualTo(speakers[row.Groups[1].Value]));
                Assert.That(line.Mode, Is.EqualTo("bark"));
            }
            Assert.That(data.Lines.Keys, Is.EquivalentTo(expected));
            Assert.That(expected.Count, Is.GreaterThanOrEqualTo(22));

            int hintCount = 0;
            foreach (Match row in Regex.Matches(s0, "(?m)^\\*\\*\\[도움\\] (T0-\\d)[^\\r\\n]+"))
            {
                string id = row.Groups[1].Value;
                DialogueHint hint = data.GetHint(id);
                string text = Regex.Match(row.Value, "\"([^\"]+)\"").Groups[1].Value.Replace("**", "");
                Assert.That(hint.Text, Is.EqualTo(text), id);
                Assert.That(hint.Desktop, Is.EqualTo(Regex.Match(row.Value, @"\(데스크톱: ([^)]+)\)").Groups[1].Value), id);
                hintCount++;
            }
            Assert.That(hintCount, Is.EqualTo(5));
            string info = Regex.Match(s0, "물가 지점에서는 정보 카드도 함께 뜬다\\. \"([^\"]+)\"").Groups[1].Value;
            Assert.That(info, Is.Not.Empty);
            Assert.That(data.GetHint("INFO-galilee").Text, Is.EqualTo(info));
            Assert.That(data.Hints.Count, Is.EqualTo(hintCount + 1));

            foreach (var speaker in speakers.Where(s => s.Key != "내레이션"))
            {
                Match row = Regex.Match(script, @"(?m)^\| " + Regex.Escape(speaker.Key) + @"[^\r\n]+?`([0-9A-F]{6})`");
                Assert.That(row.Success, Is.True, speaker.Key);
                Assert.That(data.GetSpeaker(speaker.Value).Name, Is.EqualTo(speaker.Key));
                Assert.That(data.GetSpeaker(speaker.Value).Color, Is.EqualTo("#" + row.Groups[1].Value));
            }
            Assert.That(data.GetSpeaker("narration").Name, Is.Empty);
        }
    }
}
