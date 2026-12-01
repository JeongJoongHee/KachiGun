using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KachiGun
{
    /// <summary>효과: 폭발·불꽃·레이저 줄(월드) + 피해 숫자·날아가는 지폐(UI)</summary>
    public class Fx : MonoBehaviour
    {
        public static Fx I;
        public RectTransform uiLayer;      // HUD 가 넣어 줌 (HUD 아래 층)
        Camera cam;

        class Anim { public Transform t; public SpriteRenderer sr; public Sprite[] frames; public float time, dur, scale, grow; public Vector2 vel; public bool fade; }
        readonly List<Anim> anims = new();
        readonly Stack<Anim> animPool = new();   // 11-08: 끝난 효과를 지우지 않고 다시 씀 (맞을 때마다 새로 만들고 지웠음)
        class Pop { public RectTransform rt; public Text tx; public Vector2 vel; public float t, dur; public object key; public double val; public bool dirty; }
        readonly List<Pop> pops = new();
        readonly Stack<Pop> popPool = new();
        class Bill { public RectTransform rt; public Vector2 start, mid, end; public float t, dur; public double gold; public bool gem; }
        readonly List<Bill> bills = new();
        readonly Stack<RectTransform> billPool = new();

        void Awake() { I = this; }

        Camera Cam => cam ? cam : (cam = Camera.main);

        // ---------- 월드 ----------
        Anim Spawn(Sprite[] fr, Vector2 p, float dur, float scale, int order)
        {
            Anim a = null;
            while (a == null && animPool.Count > 0) { a = animPool.Pop(); if (!a.t) a = null; }
            if (a == null)
            {
                var go = new GameObject("Fx");
                a = new Anim { t = go.transform, sr = go.AddComponent<SpriteRenderer>() };
            }
            else a.t.gameObject.SetActive(true);
            a.t.SetPositionAndRotation(p, Quaternion.identity);
            a.t.localScale = Vector3.one * scale;
            a.sr.sprite = fr[0];
            a.sr.sortingOrder = order;
            a.sr.color = Color.white;
            a.frames = fr; a.dur = dur; a.scale = scale; a.time = 0; a.vel = Vector2.zero; a.fade = false; a.grow = 0;
            anims.Add(a);
            return a;
        }

        Sprite[] boom;
        Sprite[] glow, boomG;
        /// <summary>grade = 미사일 등급 (11-04 요청_02: 터질 때 등급 색으로 — 뒤에 등급 색 빛 + 불꽃을 그 색으로 물들임). -1 = 원래 주황</summary>
        /// 12-01 quiet = 소리 · 화면 흔들림 없이 (생존의 던전 연쇄 폭발이 아주 많아서), 효과가 이미 많으면 안 그림
        public void Boom(Vector2 p, float radius, int grade = -1, bool quiet = false)
        {
            if (quiet && anims.Count > 110) return;
            boom ??= new[] { Art.Get("Gen/boom_0", 100), Art.Get("Gen/boom_1", 100), Art.Get("Gen/boom_2", 100) };
            float sc = Mathf.Max(0.6f, radius * 0.85f);
            // 11-14 요청_05: 미사일(등급 폭발) 그림이 커서 보스 체력 바를 가림 → 그림만 Missile_Fx_Scale 배 (피해 범위 splash 는 그대로)
            float fxMul = grade < 0 ? 1f : Mathf.Clamp((float)Tables.C("Missile_Fx_Scale", 0.55), 0.2f, 1.5f);
            sc *= fxMul;
            Anim a;
            if (grade < 0) { a = Spawn(boom, p, 0.45f, sc, 21000); a.fade = true; }
            else
            {
                // 흑백 폭발(boom_g, icon_gen.py)에 등급 색을 곱함 → 밝은 곳은 밝은 등급 색 · 가운데는 살짝 희게
                boomG ??= new[] { Art.Get("Gen/boom_g_0", 100), Art.Get("Gen/boom_g_1", 100), Art.Get("Gen/boom_g_2", 100) };
                var c = Tables.GradeColor(grade);
                a = Spawn(boomG, p, 0.45f, sc, 21000); a.fade = true;
                a.sr.color = Color.Lerp(c, Color.white, 0.12f);
                glow ??= new[] { Art.Glow };
                var g = Spawn(glow, p, 0.35f, (radius * 2.6f + 0.6f) * fxMul, 20999);
                g.fade = true; g.scale = -1;
                g.sr.color = new Color(c.r, c.g, c.b, 0.85f);
            }
            if (quiet) return;
            AudioManager.Play(AudioManager.Sfx.Boom);
            CamShake(0.12f);
        }

        Sprite[] spark;
        public void Spark(Vector2 p, bool big)
        {
            if (anims.Count > 120) return;
            spark ??= new[] { Art.Get("Gen/spark", 100) };
            var a = Spawn(spark, p + Random.insideUnitCircle * 0.1f, 0.12f, big ? 0.5f : 0.32f, 21000);
            a.fade = true;
            a.t.rotation = Quaternion.Euler(0, 0, Random.Range(0, 90f));
        }

        Sprite[] gem;
        public void Sparkle(Vector2 p)
        {
            gem ??= new[] { Art.Get("UI/icon_gem", 100) };
            for (int i = 0; i < 4; i++)
            {
                var a = Spawn(gem, p, 0.45f, 0.25f, 21000);
                a.vel = Random.insideUnitCircle.normalized * 3f + Vector2.up * 2f;
                a.fade = true;
            }
        }

        Sprite[] beam;
        public void Beam(Vector2 from, Vector2 dir, float len, int grade, float thickMul = 1f)
        {
            beam ??= new[] { Art.Get("Bullet/laser_beam", 100f, new Vector2(0, 0.5f)) };
            var a = Spawn(beam, from, 0.14f, 1f, 20500);
            a.t.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            float thick = (1f + Mathf.Clamp(grade - 4, 0, 4) * 0.3f) * thickMul;   // 11-20 프리즘 과부하 = 굵게
            a.t.localScale = new Vector3(len / 0.32f, thick * 1.3f, 1);
            a.scale = -1;   // 크기 고정
            a.fade = true;
            if (grade >= 5) a.sr.color = grade >= 6 ? new Color(1f, 0.7f, 1f) : new Color(0.75f, 1f, 0.8f);
        }

        // ---------- 11-20 2차 업데이트: 연쇄 번개 · 충격파 ----------
        /// <summary>a → b 지그재그 번개 (레이저 줄 그림을 하늘색으로 · 3토막)</summary>
        public void Bolt(Vector2 a, Vector2 b)
        {
            if (anims.Count > 150) return;
            beam ??= new[] { Art.Get("Bullet/laser_beam", 100f, new Vector2(0, 0.5f)) };
            Vector2 d = b - a, n = new Vector2(-d.y, d.x).normalized;
            Vector2 p1 = a + d * 0.33f + n * Random.Range(-0.35f, 0.35f), p2 = a + d * 0.66f + n * Random.Range(-0.35f, 0.35f);
            Seg(a, p1); Seg(p1, p2); Seg(p2, b);
        }

        void Seg(Vector2 a, Vector2 b)
        {
            var s = Spawn(beam, a, 0.28f, 1f, 20600);   // 번개는 조금 오래 (0.18초는 눈에 잘 안 띔)
            Vector2 d = b - a;
            s.t.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            s.t.localScale = new Vector3(d.magnitude / 0.32f, 1.0f, 1);
            s.scale = -1; s.fade = true;
            s.sr.color = new Color(0.65f, 0.92f, 1f);
        }

        Sprite[] ringFx;
        /// <summary>앞으로 퍼지는 충격파 고리 (반지름 radius)</summary>
        public void Wave(Vector2 p, float radius)
        {
            ringFx ??= new[] { Art.Ring };
            var a = Spawn(ringFx, p, 0.4f, 1f, 20800);
            a.grow = radius * 2f / 0.7f * 0.5f; a.fade = true; a.scale = -1;
            a.sr.color = new Color(1f, 0.92f, 0.6f);
            CamShake(0.08f);
        }

        float shake;
        /// <summary>11-14 요청_05: 설정 › 화면 진동 (미사일 터질 때 화면 흔들림). 기기 설정(PlayerPrefs) — 세이브 칸을 늘리지 않음</summary>
        const string ShakeKey = "Kachi.Shake";
        public static bool ShakeOn
        {
            get => PlayerPrefs.GetInt(ShakeKey, 1) == 1;
            set { PlayerPrefs.SetInt(ShakeKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }
        public float ShakeLeft => shake;
        public void CamShake(float s)
        {
            if (!ShakeOn) { if (shake > 0) { shake = 0; if (Field.I) Cam.transform.position = new Vector3(0, 0, -10); } return; }
            shake = Mathf.Max(shake, s);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = anims.Count - 1; i >= 0; i--)
            {
                var a = anims[i];
                a.time += dt;
                float k = a.time / a.dur;
                if (k >= 1 || a.t == null) { if (a.t) { a.t.gameObject.SetActive(false); animPool.Push(a); } anims.RemoveAt(i); continue; }
                a.sr.sprite = a.frames[Mathf.Min(a.frames.Length - 1, (int)(k * a.frames.Length))];
                if (a.vel != Vector2.zero) { a.t.position += (Vector3)(a.vel * dt); a.vel += Vector2.down * 9f * dt; }
                if (a.fade) { var c = a.sr.color; c.a = 1 - k; a.sr.color = c; }
                if (a.scale > 0 && a.frames.Length > 1) a.t.localScale = Vector3.one * a.scale * (0.7f + k * 0.5f);
                if (a.grow > 0) a.t.localScale = Vector3.one * a.grow * (0.25f + 0.75f * Mathf.Sqrt(k));   // 11-20 충격파 고리가 퍼짐
            }

            if (shake > 0 && Field.I)
            {
                shake -= Time.unscaledDeltaTime;
                Cam.transform.position = new Vector3(Random.Range(-1f, 1f) * 0.06f, Random.Range(-1f, 1f) * 0.06f, -10);
                if (shake <= 0) Cam.transform.position = new Vector3(0, 0, -10);
            }

            UpdatePops(Time.unscaledDeltaTime);
            UpdateBills(Time.unscaledDeltaTime);
        }

        // ---------- UI: 피해 숫자 ----------
        /// <summary>피해 숫자. key(맞은 대상)가 같고 막 뜬 숫자(0.3초 안)가 있으면 새로 띄우지 않고 그 숫자에 더함
        /// — 11-04: 레이저·속사로 빠르게 맞으면 숫자가 겹쳐 읽을 수 없던 것</summary>
        /// <summary>11-20 GameManager.Damage 가 치명타일 때 켜 두는 동안 뜨는 숫자 = 노란 큰 글자 + "!" (합치지 않음)</summary>
        public static bool critHit;

        public void Damage(Vector2 world, double dmg, bool big, object key = null)
        {
            if (!uiLayer) return;
            if (critHit)
            {
                if (pops.Count > 40) return;
                var cp = PopText(world + Vector2.up * 0.2f, Num.F(dmg) + "!", new Color(1f, 0.82f, 0.18f), big ? 58 : 48, 0.75f);
                if (cp != null) { cp.key = null; cp.val = dmg; }
                return;
            }
            if (key != null)
                foreach (var q in pops)
                    if (q.key == key && q.t < 0.3f)
                    {
                        q.val += dmg;
                        q.dirty = true;                  // 글자는 이 프레임 끝에 한 번만 (산탄 5알이 한꺼번에 맞으면 5번 다시 만들었음)
                        q.t = Mathf.Min(q.t, 0.04f);     // 다시 톡 커짐
                        return;
                    }
            if (pops.Count > 40) return;
            var p = PopText(world, Num.F(dmg), big ? new Color(1f, 0.45f, 0.35f) : Color.white, big ? 50 : 38, 0.7f);
            if (p != null) { p.key = key; p.val = dmg; }
        }

        public void Text(Vector2 world, string s, Color c, int size, float dur = 0.7f) => PopText(world, s, c, size, dur);

        Pop PopText(Vector2 world, string s, Color c, int size, float dur)
        {
            if (!uiLayer) return null;
            var p = popPool.Count > 0 ? popPool.Pop() : null;
            if (p == null)
            {
                var tx = UIKit.Label(uiLayer, "", size, c, TextAnchor.MiddleCenter);
                tx.rectTransform.sizeDelta = new Vector2(300, 80);
                tx.raycastTarget = false;
                p = new Pop { rt = tx.rectTransform, tx = tx };
            }
            p.rt.gameObject.SetActive(true);
            p.tx.text = s; p.tx.color = c; p.tx.fontSize = Art.FontSize(size);
            p.tx.canvasRenderer.SetAlpha(1f);
            p.dirty = false;
            p.rt.anchoredPosition = WorldToUi(world);
            p.vel = new Vector2(Random.Range(-30f, 30f), 260f);
            p.t = 0; p.dur = dur; p.key = null; p.val = 0;
            pops.Add(p);
            return p;
        }

        void UpdatePops(float dt)
        {
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i];
                p.t += dt;
                if (p.dirty) { p.dirty = false; p.tx.text = Num.F(p.val); }
                p.rt.anchoredPosition += p.vel * dt;
                p.vel *= 1 - dt * 5f;
                float k = p.t / p.dur;
                // 11-08: 흐려지기 = 그리는 쪽 투명도만 (글자 색을 바꾸면 글자·테두리 그물을 매 프레임 다시 만듦)
                p.tx.canvasRenderer.SetAlpha(k < 0.6f ? 1 : Mathf.Max(0, 1 - (k - 0.6f) / 0.4f));
                float s = k < 0.12f ? 1.3f - k * 2.5f : 1f;
                p.rt.localScale = Vector3.one * s;
                if (k >= 1) { p.rt.gameObject.SetActive(false); pops.RemoveAt(i); popPool.Push(p); }
            }
        }

        Canvas uiRoot;

        public Vector2 WorldToUi(Vector2 world)
        {
            Vector2 sp = Cam.WorldToScreenPoint(world);
            if (!uiRoot) uiRoot = uiLayer.GetComponentInParent<Canvas>().rootCanvas;   // 11-08: 숫자·돈마다 찾지 않음
            var c = uiRoot;
            var uiCam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;   // 시험 캡처는 카메라 모드
            RectTransformUtility.ScreenPointToLocalPointInRectangle(uiLayer, sp, uiCam, out var lp);
            return lp;
        }

        // ---------- UI: 지폐·다이아가 위 표시판으로 날아감 ----------
        public void Money(Vector2 world, double gold, int count, bool gemIcon = false)
        {
            if (!uiLayer || HUD.I == null) return;
            count = Mathf.Clamp(count, 1, 5);
            Vector2 start = WorldToUi(world);
            var target = gemIcon ? HUD.I.gemIcon : HUD.I.goldIcon;
            Vector2 end = uiLayer.InverseTransformPoint(target.position);
            for (int i = 0; i < count; i++)
            {
                if (bills.Count > 60) { if (gemIcon) SaveData.Cur.gems += gold / count; else SaveData.Cur.gold += gold / count; continue; }
                var rt = billPool.Count > 0 ? billPool.Pop() : null;
                if (rt == null) { rt = UIKit.Img(uiLayer, Art.Get("UI/icon_money"), new Vector2(64, 66)).rectTransform; rt.GetComponent<Image>().raycastTarget = false; }
                rt.gameObject.SetActive(true);
                rt.GetComponent<Image>().sprite = gemIcon ? Art.Get("UI/icon_gem") : Art.Get("UI/icon_money");
                rt.sizeDelta = gemIcon ? new Vector2(56, 56) : new Vector2(60, 62);
                rt.anchoredPosition = start;
                var mid = start + Random.insideUnitCircle * 110f + Vector2.up * 40f;
                bills.Add(new Bill { rt = rt, start = start, mid = mid, end = end, t = -i * 0.05f, dur = 0.75f, gold = gold / count, gem = gemIcon });
            }
        }

        void UpdateBills(float dt)
        {
            for (int i = bills.Count - 1; i >= 0; i--)
            {
                var b = bills[i];
                b.t += dt;
                float k = Mathf.Clamp01(b.t / b.dur);
                Vector2 p;
                if (k < 0.35f) p = Vector2.Lerp(b.start, b.mid, Ease(k / 0.35f));
                else p = Vector2.Lerp(b.mid, b.end, EaseIn((k - 0.35f) / 0.65f));
                b.rt.anchoredPosition = p;
                b.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(b.t * 20f) * 15f);
                if (b.t >= b.dur)
                {
                    if (b.gem) SaveData.Cur.gems += b.gold; else SaveData.Cur.gold += b.gold;
                    AudioManager.Play(AudioManager.Sfx.Coin);
                    HUD.I?.Bump(b.gem);
                    b.rt.gameObject.SetActive(false);
                    billPool.Push(b.rt);
                    bills.RemoveAt(i);
                }
            }
        }

        /// <summary>날아가는 중인 돈을 바로 넣는다 (던전 들어가기·저장 전)</summary>
        public void FlushMoney()
        {
            foreach (var b in bills) { if (b.gem) SaveData.Cur.gems += b.gold; else SaveData.Cur.gold += b.gold; b.rt.gameObject.SetActive(false); billPool.Push(b.rt); }
            bills.Clear();
        }

        static float Ease(float x) => 1 - (1 - x) * (1 - x);
        static float EaseIn(float x) => x * x;
    }
}
