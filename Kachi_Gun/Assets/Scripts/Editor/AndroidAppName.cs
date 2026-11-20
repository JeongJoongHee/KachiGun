using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor.Android;
using UnityEngine;

namespace KachiGun.EditorTools
{
    /// <summary>
    /// 휴대폰 홈 화면의 앱 이름: 한국어 폰 = "카피바라 vs 좀비" · 그 밖의 언어 = "Capy vs Zombies".
    /// 11-04: 삼성 런처는 띄어쓰기에서만 두 줄로 나눠서 "카피바라vs좀비"(띄어쓰기 없음)는 뒤가 잘렸음 → 띄어 씀 (스토어 제목은 Play Console 에서 따로).
    /// 안드로이드 빌드 때 만들어지는 Gradle 프로젝트에서 values/strings.xml 의 app_name 을 영어로,
    /// values-ko/strings.xml 을 새로 만들어 한국어로 넣음 (서바이벌 AndroidAppName 방식 + 언어별).
    /// 11-20: Play Console 의 "android.hardware.screen.portrait 필수 하드웨어 기능 선언" 오류 해결을 위해
    /// unityLibrary AndroidManifest.xml 에 android.hardware.screen.portrait (required="false") 를 함께 추가.
    /// </summary>
    public class AndroidAppName : IPostGenerateGradleAndroidProject
    {
        public const string NameKo = "카피바라 vs 좀비";
        public const string NameEn = "Capy vs Zombies";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            // path = …/unityLibrary → 그 위 = Gradle 프로젝트 루트
            string root = Path.GetFullPath(Path.Combine(path, ".."));
            int changed = 0;
            foreach (var module in new[] { "launcher", "unityLibrary" })
            {
                string res = Path.Combine(root, module, "src", "main", "res");
                string file = Path.Combine(res, "values", "strings.xml");
                if (!File.Exists(file)) continue;
                string text = File.ReadAllText(file);
                if (!Regex.IsMatch(text, "<string name=\"app_name\">")) continue;
                File.WriteAllText(file, Regex.Replace(text, "<string name=\"app_name\">[^<]*</string>", $"<string name=\"app_name\">{NameEn}</string>"), new System.Text.UTF8Encoding(false));
                string ko = Path.Combine(res, "values-ko");
                Directory.CreateDirectory(ko);
                File.WriteAllText(Path.Combine(ko, "strings.xml"),
                    $"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<resources>\n  <string name=\"app_name\">{NameKo}</string>\n</resources>\n",
                    new System.Text.UTF8Encoding(false));
                changed++;
            }
            if (changed > 0) Debug.Log($"[AndroidAppName] 앱 이름 = {NameEn} / 한국어 {NameKo} (모듈 {changed}개)");
            else Debug.LogWarning("[AndroidAppName] strings.xml 에서 app_name 을 못 찾음 — 앱 이름이 productName 그대로 들어감");

            // 11-20: screenOrientation="portrait" 로 인한 암묵적 필수 하드웨어 선언(android.hardware.screen.portrait)을 선택사항으로 표시
            string manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (File.Exists(manifest))
            {
                string xml = File.ReadAllText(manifest);
                if (!xml.Contains("android.hardware.screen.portrait"))
                {
                    const string tag = "<uses-feature android:name=\"android.hardware.screen.portrait\" android:required=\"false\" />\n  ";
                    int idx = xml.IndexOf("<application", StringComparison.Ordinal);
                    if (idx >= 0)
                    {
                        File.WriteAllText(manifest, xml.Insert(idx, tag), new System.Text.UTF8Encoding(false));
                        Debug.Log("[AndroidAppName] AndroidManifest.xml 에 android.hardware.screen.portrait (required=false) 추가");
                    }
                    else Debug.LogWarning("[AndroidAppName] AndroidManifest.xml 에서 <application 을 못 찾음");
                }
            }
        }
    }
}
