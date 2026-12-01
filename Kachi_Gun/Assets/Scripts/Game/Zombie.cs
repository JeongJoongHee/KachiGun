using UnityEngine;

namespace KachiGun
{
    /// <summary>
    /// 좀비: 오른쪽 화면 밖에서 나와 왼쪽으로 곧장 걸어오다 분대 앞에서 멈춰 꿈틀댄다(플레이어를 공격하지는 않음 — 기획서 12장).
    /// 걷기·멈춤 = 뼈대 그림(RigView — tools/rig_gen.py 가 심은 뼈를 Unity 2D Animation SpriteSkin 으로 휘게 함):
    ///   번갈아 발을 들어 내딛고(디딘 발은 땅에 붙음), 팔·무기·머리가 흔들림. 멈춰 있을 땐 꿈틀·허우적.
    /// 맞기·죽기 = 원래 그림(맞기 · 죽기 · 맞기 흰 실루엣). 뼈대 데이터가 없으면 예전 걷기 4장으로.
    /// </summary>
    public class Zombie : Target
    {
        public ZombieRow row;
        public double gold;
        public bool isBoss, standStill;
        public bool execShown;   // 11-20 보스 처형 글자를 띄웠음
        float slowEnd, slowK;    // 11-20 빙결 · 얼음 수정: slowEnd(Time.time) 까지 이동 속도 x (1 - slowK)
        SpriteRenderer frostSr;
        Sprite[] f;
        SpriteRenderer flash, shadow;
        Vector3 shadowScale;
        float speed, hitT, flashT, dieT, idlePhase, stopDist, scale, stride, walkDist;
        int dir = -1;          // 보는 방향 (-1 = 왼쪽)
        Vector2 knock;
        RigView rig;           // 뼈대 그림(없으면 null)
        bool retreating;       // 보스 실패: 오른쪽으로 물러나는 중
        float fallFrom;        // 쓰러질 때 높이
        // 11-04 움직임 다듬기: 지금 속도(출발·멈춤을 부드럽게) · 걷기↔멈춤 섞는 정도 · 번쩍임 쉬는 시간
        float curSpeed, walkW, flashCool;
        bool shaderFlash;      // 번쩍임 = 그림을 하얗게 물들임(SpriteFlash). false = 예전 흰 실루엣 덮기
        int tint;              // 11-11 색 변형 0 = 원래 초록 · 1 붉은 · 2 푸르딩딩 · 3 보라 (Art.TintColor)
        bool blastPending;     // 11-11 드럼통: 쓰러진 뒤 잠깐 있다 펑
        // 12-01 생존의 던전: 한 판 상태(없으면 null) · 이동 배율 · 이번에 맞을 넉백 배율
        public SurvMark sm;
        public float runMul = 1f, runKnock = 1f;
        float halfW = 0.65f;   // 그림 반 너비 (화면 끝에 걸치지 않게)
        bool entered;          // 화면 안에 들어왔음 (던전: 그 뒤로는 밖으로 못 나감)
        static readonly System.Collections.Generic.List<Target> blastBuf = new();

        const float HitTime = 0.16f, FlashTime = 0.09f;
        static float ApproachSpeed => Mathf.Max(0f, (float)Tables.C("Horde_Approach_Speed", 0.4));
        /// <summary>쓰러진 뒤 사라지기까지 (11-15 보스는 마지막 말풍선이 보이게 더 오래)</summary>
        float DieLife => isBoss ? 2.4f : 1.15f;
        public static bool Treadmill, TreadmillStop;   // 시험 촬영: 제자리 걷기 · 그 자리에서 멈춤

        public static Zombie Spawn(ZombieRow r, Vector2 pos, double hp, double gold, float scaleMul = 1f, bool boss = false, int tint = 0)
        {
            var go = new GameObject("Z_" + r.id);
            go.transform.position = pos;
            var z = go.AddComponent<Zombie>();
            z.row = r; z.isBoss = boss;
            z.hp = z.maxHp = hp; z.gold = gold;
            z.f = Art.Zombie(r.id);
            z.scale = r.scale * scaleMul;
            z.MakeBody(z.f[Art.ZWalk], z.scale);
            z.rig = RigView.Create(z.body, "z_" + r.id);
            if (z.rig) { z.rig.Flip = true; z.sr.enabled = false; }
            z.speed = Random.Range(r.speedMin, r.speedMax);      // Zombie_Master Actual_Speed_Min~Max
            z.idlePhase = Random.value * 10f;
            z.walkDist = Random.value;
            z.stride = 0.15f * z.scale;                 // 이만큼 걸을 때마다 다음 걷기 그림 (뼈대는 아래에서 다리 길이로 다시 정함)
            z.stopDist = Random.Range(r.stopMin, r.stopMax);     // 멈춘 좀비가 한 줄로 겹치지 않게 앞뒤로 퍼짐 (StopDist_Min~Max)
            if (z.rig)
            {
                // 11-04: 좀비마다 조금씩 다른 걸음 + 디딘 발이 안 미끄러지는 걸음 길이
                var rv = z.rig;
                float baseSw = Mathf.Max(rv.data.A("A", 18), 16f);
                rv.swing = Mathf.Clamp(baseSw * Mathf.Clamp(z.speed / 1.1f, 0.85f, 1.25f) * Random.Range(0.92f, 1.08f), 12f, 26f);
                rv.lean = Random.Range(0f, 4f);
                rv.headTilt = Random.Range(-3f, 3f);
                rv.armRaise = Random.Range(0f, 6f);
                rv.limp = Random.value < 0.3f ? Random.Range(0.12f, 0.28f) : 0f;
                float step = rv.StepLen;
                z.stride = step > 0.01f ? step * z.scale : (rv.data.kind == "crawl" ? 0.12f : 0.15f) * z.scale;
            }
            z.height = r.height * scaleMul;
            z.radius = r.radius * scaleMul;
            z.sr.flipX = true;      // 그림은 오른쪽을 봄 → 분대(왼쪽)를 보게
            if (z.f[Art.ZWalk]) z.halfW = Mathf.Clamp(z.f[Art.ZWalk].bounds.extents.x * z.scale * 0.8f, 0.4f, 2.2f);

            var fg = new GameObject("Flash");
            fg.transform.SetParent(z.body, false);
            z.flash = fg.AddComponent<SpriteRenderer>();
            z.flash.sprite = z.f[Art.ZFlash];
            z.flash.color = new Color(1, 1, 1, 0);
            if (Art.FlashMat)
            {
                z.shaderFlash = true;
                Art.UseFlash(z.sr);
                if (z.rig) Art.UseFlash(z.rig.sr);
                z.flash.enabled = false;
                z.tint = tint;
                z.sr.color = Art.TintColor(tint);
                if (z.rig) z.rig.sr.color = Art.TintColor(tint);
            }
            // 발밑 그림자 (기어 다니는 좀비는 몸이 길어서 넓게)
            z.shadow = Art.Shadow(go.transform, r.shadowW * scaleMul, r.shadowH * scaleMul);
            z.shadowScale = z.shadow.transform.localScale;
            return z;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (retreating) { RetreatTick(dt); return; }
            if (dead) { DieAnim(dt); return; }

            // 넉백
            if (knock.sqrMagnitude > 0.0001f)
            {
                transform.position = KeepIn(Field.I.Clamp((Vector2)transform.position + knock * dt, 0.3f));
                knock = Vector2.MoveTowards(knock, Vector2.zero, dt * 10f);
            }

            bool moving = false;
            var sq = Squad.I;
            float want = 0f;   // 가고 싶은 속도
            if (!standStill && sq != null && sq.Leader != null)
            {
                // 왼쪽으로 곧장 걸어와 분대 맨 앞(가장 오른쪽 카피바라)에서 stopDist 만큼 떨어져 멈춤 — 높이는 그대로
                // 11-04: 멈출 자리 0.6칸 앞부터 천천히 · 맞으면 그 자리 정지 대신 비틀거리며 느리게(35%)
                float front = float.MinValue;
                foreach (var c in sq.cats) front = Mathf.Max(front, c.transform.position.x);
                // 11-15 전진: 보스는 분대에서 Boss_Stop_Dist 칸 앞에서 멈춤 (바로 앞까지 오면 말풍선이 겹치고 답답해 보임)
                bool adv = GameManager.I != null && GameManager.I.AdvanceMode;
                float stop = (adv || sm != null) && isBoss ? Mathf.Max(stopDist, (float)Tables.C("Boss_Stop_Dist", 4.0)) : stopDist;
                float left = Pos.x - (front + stop);
                // 11-20 본진: 보스가 아니면 울타리 앞(울타리 + 몸 반지름 + 조금씩 다른 거리)까지 와서 멈추고 때림
                atWall = false;
                if (!isBoss && BaseWall.Active)
                {
                    float wx = BaseWall.FrontX;
                    left = Pos.x - (wx + radius * 0.7f + Mathf.Max(0f, stopDist - row.stopMin) * 0.25f);
                    atWall = left <= 0.05f && Pos.x <= wx + radius + (float)Tables.C("Base_Reach", 1.2);
                }
                // 11-15 전진(Advance_On): 무리는 다 같이 Horde_Approach_Speed 로 천천히 (빠른 좀비만 튀어나와 무리가 풀리지 않게)
                float sp = (adv ? Mathf.Min(speed, ApproachSpeed) : speed) * runMul;
                if (Treadmill) want = TreadmillStop ? 0f : speed;
                else if (left > 0f) want = sp * Mathf.Clamp01(left / 0.6f + 0.15f);
                if (hitT > 0) want *= 0.35f;
                if (slowEnd > Time.time) want *= 1f - slowK;   // 11-20 빙결
                if (stunEnd > Time.time) want = 0f;   // 12-01 기절
            }
            curSpeed = Mathf.MoveTowards(curSpeed, want, speed * 5f * dt);
            if (curSpeed > 0.01f)
            {
                moving = true;
                dir = -1;
                if (Treadmill) walkDist += curSpeed * dt / stride;
                else
                {
                    Vector2 step = new Vector2(-curSpeed * dt, 0f);
                    // 서로 겹치지 않게 살짝 밀기
                    foreach (var t in All)
                    {
                        if (t == this || !(t is Zombie) || t.dead) continue;
                        Vector2 d = Pos - t.Pos;
                        float m = d.magnitude, w = (radius + t.radius) * 0.9f;
                        if (m < w && m > 0.001f) step += d / m * (w - m) * dt * 4f;
                    }
                    Vector2 before = Pos;
                    transform.position = Field.I.Clamp(Pos + step, 0.3f);
                    walkDist += Mathf.Max(0f, before.x - transform.position.x) / stride;   // 앞으로 간 만큼만 걸음 (옆으로 밀린 건 빼고)
                }
            }
            // 11-20 의견 "좀비는 본진을 넘지 않게": 울타리가 있는 판이면 울타리 앞(몸 반지름 절반)보다 왼쪽으로 못 감 (밀치기 · 넉백 · 무리 겹침 모두)
            if (BaseWall.Visible)
            {
                float minX = BaseWall.FrontX + radius * 0.5f;
                if (transform.position.x < minX) transform.position = new Vector3(minX, transform.position.y, transform.position.z);
            }
            KeepScreen();
            AttackTick(dt);
            walkW = Mathf.MoveTowards(walkW, moving ? 1f : 0f, dt * (moving ? 6f : 3.5f));
            sr.flipX = flash.flipX = dir < 0;

            if (hitT > 0) hitT -= dt;
            float hitK = Mathf.Clamp01(hitT / HitTime);
            if (rig)
            {
                // 뼈대: 걷기 ↔ 꿈틀을 섞고, 맞으면 같은 그림이 뒤로 젖혀졌다 돌아옴 (정지 그림으로 안 바뀜)
                ShowRig(true);
                rig.Flip = dir < 0;
                idlePhase += dt * (standStill ? 2.2f : 3.5f);
                float hk = hitK * hitK * (3f - 2f * hitK);
                rig.ZombiePose(walkDist / 4f % 1f, idlePhase, walkW, hk);
                body.localScale = new Vector3(scale * (1f + hk * 0.06f), scale * (1f - hk * 0.05f), 1);
                body.localPosition = Vector3.zero;
                body.localRotation = Quaternion.Euler(0, 0, -dir * 1.5f * walkW);
                shadow.transform.localScale = shadowScale;
                if (row.Hop) HopPose();
                else if (row.Slide) body.localRotation = Quaternion.Euler(0, 0, -dir * (1.5f + 5f * walkW));   // 스키: 앞으로 숙이고 미끄러짐
            }
            else if (hitK > 0)
            {
                // (뼈대 없는 그림) 맞음: 맞기 그림 + 흰색 번쩍 + 찌그러졌다 돌아옴 + 뒤로 젖힘
                float k = hitK;
                sr.sprite = f[Art.ZHit];
                ShowRig(false);
                body.localScale = new Vector3(scale * (1f + k * 0.14f), scale * (1f - k * 0.12f), 1);
                body.localRotation = Quaternion.Euler(0, 0, -dir * -8f * k);
                body.localPosition = Vector3.zero;
            }
            else
            {
                int frame = 1;
                float bob = 0, rot = 0;
                if (moving)
                {
                    frame = (int)walkDist % 4;
                    float ph = walkDist * Mathf.PI;                 // 프레임 2장마다 한 번 오르내림
                    bob = Mathf.Abs(Mathf.Cos(ph)) * 0.045f * scale; // 다리 모은 프레임(1·3)에서 위
                    rot = -dir * (3f + Mathf.Sin(ph * 0.5f) * 2.5f); // 앞으로 기울고 좌우로 비틀
                }
                else
                {
                    // 멈춰 있을 때: 다리 모은 그림으로 숨 쉬듯 흔들 (분대 앞에서 꿈틀)
                    idlePhase += dt * (standStill ? 2.2f : 3.5f);
                    frame = 1;
                    bob = 0;
                    rot = Mathf.Sin(idlePhase) * 3f;
                    float br = Mathf.Sin(idlePhase * 2f) * 0.025f;
                    body.localScale = new Vector3(scale * (1 - br * 0.5f), scale * (1 + br), 1);
                }
                if (!rig)
                {
                    sr.sprite = f[Art.ZWalk + frame];
                    if (moving) body.localScale = Vector3.one * scale;
                    body.localPosition = new Vector3(0, bob, 0);
                    body.localRotation = Quaternion.Euler(0, 0, rot);
                    shadow.transform.localScale = shadowScale * (1f - bob / scale * 1.6f);
                }
            }

            if (lungeT > 0)
            {
                // 때리는 몸짓: 울타리 쪽으로 확 숙였다 돌아옴
                float k = Mathf.Sin(Mathf.Clamp01(1f - lungeT / LungeTime) * Mathf.PI);
                body.localPosition += new Vector3(-0.2f * scale * k, -0.03f * scale * k, 0);
                body.localRotation *= Quaternion.Euler(0, 0, 9f * k);
            }

            UpdateFlash(dt);
            if (frostSr && frostSr.enabled && slowEnd <= Time.time) frostSr.enabled = false;
        }

        // ---------- 11-20 본진: 울타리 앞에서 때리기 ----------
        bool atWall;
        float atkT = -1f, lungeT, atkSlowEnd, atkSlowK;
        const float LungeTime = 0.28f;
        /// <summary>지금 울타리를 때리는 중 (시험용)</summary>
        public bool AtWall => atWall && !dead;
        /// <summary>얼음 수정으로 공격 속도가 느려진 동안</summary>
        public bool AttackSlowed => atkSlowEnd > Time.time;

        void AttackTick(float dt)
        {
            if (lungeT > 0) lungeT -= dt;
            if (!atWall || isBoss || standStill || BaseWall.I == null) { atkT = -1f; return; }
            float gap = Mathf.Max(0.2f, (float)Tables.C("Base_Hit_Gap", 1.0));
            if (atkT < 0) atkT = gap * Random.Range(0.3f, 1f);   // 처음 닿으면 조금 뒤에 첫 대
            float rate = stunEnd > Time.time ? 0f : AttackSlowed ? 1f - atkSlowK : 1f;
            atkT -= dt * rate;
            if (atkT > 0) return;
            atkT = gap * Random.Range(0.85f, 1.15f);
            lungeT = LungeTime;
            double dmg = Tables.C("Base_Hit_Dmg", 1) * (row != null ? System.Math.Max(0.5, row.hpMul) : 1.0);
            if (BaseWall.I.Hit(this, dmg))
            {
                Fx.I?.Spark(new Vector2(BaseWall.FrontX - 0.1f, Center.y), false);
                // 얼음 수정: 때린 좀비를 확률로 Crystal_Time 초 동안 공격 속도 - %
                double cp = Tactics.CrystalChance;
                if (cp > 0 && Random.value * 100 < cp)
                {
                    atkSlowEnd = Time.time + (float)Tables.C("Crystal_Time", 3);
                    atkSlowK = Mathf.Clamp01((float)Tactics.CrystalSlow / 100f);
                    Slow(0f, (float)Tables.C("Crystal_Time", 3));   // 파란 빛만 (이동은 이미 멈춰 있음)
                }
            }
        }

        /// <summary>11-20 느리게 (빙결 · 얼음 수정): k = 줄이는 몫(0.4 = 40%), 더 센 쪽 · 더 늦게 끝나는 쪽으로. 파란 빛을 덮음 (좀비 색 칸은 색 번호를 숨겨 써서 건드리지 않음)</summary>
        public void Slow(float k, float time)
        {
            if (dead) return;
            float now = Time.time;
            slowK = slowEnd > now ? Mathf.Max(slowK, k) : k;
            slowEnd = Mathf.Max(slowEnd, now + time);
            if (!frostSr)
            {
                var g = new GameObject("Frost");
                g.transform.SetParent(transform, false);
                g.transform.localPosition = new Vector3(0, height * 0.5f, 0);
                g.transform.localScale = new Vector3(radius * 3.2f, height * 1.3f, 1);
                frostSr = g.AddComponent<SpriteRenderer>();
                frostSr.sprite = Art.Glow;
                frostSr.color = new Color(0.45f, 0.78f, 1f, 0.6f);
            }
            frostSr.enabled = true;
        }
        public bool Slowed => slowEnd > Time.time;
        float frozenEnd;
        /// <summary>빙결 탄두로 빙결됨 (2차 수정: 받는 피해 + Frost_Dmg_Bonus) — 얼음 수정의 느려짐과 구분</summary>
        public bool Frozen => frozenEnd > Time.time;
        public void Freeze(float k, float time) { Slow(k, time); frozenEnd = Mathf.Max(frozenEnd, Time.time + time); }
        // ---------- 12-01 생존의 던전 ----------
        float stunEnd;
        public bool Stunned => stunEnd > Time.time;
        /// <summary>잠깐 멈춤 (이동 · 공격)</summary>
        public void Stun(float t) { if (dead || isBoss) return; stunEnd = Mathf.Max(stunEnd, Time.time + t); Slow(0f, t); }
        /// <summary>밀어냄 (보스는 안 밀림)</summary>
        public void Push(Vector2 v) { if (!dead && !isBoss) knock = v; }
        /// <summary>본진 때리는 속도를 느리게</summary>
        public void SlowAttack(float k, float t) { atkSlowEnd = Mathf.Max(atkSlowEnd, Time.time + t); atkSlowK = Mathf.Clamp01(k); }
        /// <summary>체력 회복 (재생 기믹)</summary>
        public void Heal(double v) { if (dead || v <= 0) return; hp = System.Math.Min(maxHp, hp + v); ShowBar(isBoss); }
        /// <summary>11-20 질주 균열: 이동 속도 배율</summary>
        public void SpeedMul(float m) => speed *= m;

        /// <summary>번쩍임: 셰이더면 몸 그림을 하얗게(보스는 약하게), 아니면 예전 흰 실루엣</summary>
        void UpdateFlash(float dt)
        {
            if (flashCool > 0) flashCool -= dt;
            if (flashT > 0) flashT -= dt;
            float a = Mathf.Clamp01(flashT / FlashTime);
            if (shaderFlash)
            {
                // 짧게 또렷한 흰색으로 튀었다가(앞 40%) 빠짐 — 보스는 약하게
                float amt = Mathf.Min(1f, a * 1.7f) * (isBoss ? 0.6f : 0.92f);
                Art.SetFlash(sr, amt);
                if (rig) Art.SetFlash(rig.sr, amt);
                return;
            }
            flash.sprite = f[Art.ZFlash];
            flash.color = new Color(1, 1, 1, a * 0.85f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (flash) flash.sortingOrder = sr.sortingOrder + 1;
            if (rig) rig.sr.sortingOrder = sr.sortingOrder;
            if (frostSr) frostSr.sortingOrder = sr.sortingOrder + 3;
        }

        /// <summary>보스 실패: 더 맞지 않고(목표에서 빠짐) 오른쪽 화면 밖으로 걸어 나간 뒤 사라짐</summary>
        public void Retreat()
        {
            retreating = true;
            dead = true;           // 총알·조준 대상에서 빠짐 (OnTargetDead 는 안 부름 = 보상 없음)
            HideBar();
            hitT = 0;
            if (frostSr) frostSr.enabled = false;
        }

        void RetreatTick(float dt)
        {
            dir = 1;
            var p = transform.position;
            float sp = Mathf.Max(speed, 1.2f) * 2.2f;
            p.x += sp * dt;
            transform.position = p;
            walkDist += sp * dt / stride;
            sr.flipX = flash.flipX = false;
            flash.color = new Color(1, 1, 1, 0);
            body.localScale = Vector3.one * scale;
            body.localPosition = Vector3.zero;
            body.localRotation = Quaternion.identity;
            if (rig) { ShowRig(true); rig.Flip = false; rig.ZombiePose(walkDist / 4f % 1f, idlePhase, 1f, 0f); }
            if (shaderFlash) { Art.SetFlash(sr, 0); if (rig) Art.SetFlash(rig.sr, 0); }
            else sr.sprite = f[Art.ZWalk + (int)walkDist % 4];
            if (p.x > Field.I.ViewHalfW + 3f) Destroy(gameObject);
        }

        /// <summary>뼈대 그림 ↔ 원래 그림(맞기·죽기) 바꾸기</summary>
        void ShowRig(bool on)
        {
            if (!rig) return;
            if (rig.sr.enabled != on) rig.sr.enabled = on;
            if (rig.gameObject.activeSelf != on) rig.gameObject.SetActive(on);   // 11-08: 쓰러진 뒤엔 뼈대 휘기 계산도 멈춤 (안 보이는데 매 프레임 계산했음)
            sr.enabled = !on;
        }

        /// <summary>쓰러짐: 털썩 떨어지며 한 번 튀고, 잠깐 누워 있다가 깜빡이며 사라짐</summary>
        void DieAnim(float dt)
        {
            dieT += dt;
            const float fall = 0.2f;
            if (knock.sqrMagnitude > 0.0001f)
            {
                var kp = transform.position + (Vector3)(knock * dt);
                kp = (Vector3)KeepIn(kp);
                transform.position = kp;
                knock = Vector2.MoveTowards(knock, Vector2.zero, dt * 8f);
            }
            float y, sy;
            if (dieT < fall)
            {
                float k = dieT / fall;
                y = fallFrom * (1 - k * k);
                sy = 1.18f - k * 0.18f;
            }
            else
            {
                float k = Mathf.Clamp01((dieT - fall) / 0.18f);
                y = Mathf.Sin(k * Mathf.PI) * 0.06f * scale;        // 바닥에 닿고 한 번 튐
                sy = 1f - Mathf.Sin(k * Mathf.PI) * 0.1f;
            }
            body.localPosition = new Vector3(0, y, 0);
            body.localScale = new Vector3(scale * (2f - sy), scale * sy, 1);
            // 쓰러지면 그림자가 몸 길이만큼 넓어지고, 몸과 같이 사라짐
            float spread = Mathf.Clamp01(dieT / 0.2f);
            shadow.transform.localScale = new Vector3(shadowScale.x * (1f + spread * 0.6f), shadowScale.y, 1);
            shadow.color = new Color(1, 1, 1, sr.color.a);
            body.localRotation = Quaternion.identity;
            if (shaderFlash) UpdateFlash(dt);     // 쓰러지는 순간 한 번 하얗게
            else flash.color = new Color(1, 1, 1, 0);

            float blink = DieLife - 0.4f;
            if (dieT > blink)
            {
                bool on = ((int)((dieT - blink) / 0.07f)) % 2 == 0;     // 깜빡깜빡
                float a = Mathf.Clamp01(1 - (dieT - blink) / 0.4f);
                sr.color = Art.TintColor(tint, on ? a : a * 0.25f);
            }
            if (blastPending && dieT >= 0.1f) { blastPending = false; Blast(); }
            if (dieT > DieLife) Destroy(gameObject);
        }

        /// <summary>11-11 강시(Move=Hop): 두 발 모아 깡총깡총 — 두 걸음마다 한 번 뛰고, 내려앉을 때 살짝 찌그러짐</summary>
        void HopPose()
        {
            float ph = walkDist * 0.5f % 1f;
            float up = Mathf.Sin(ph * Mathf.PI);
            float land = Mathf.Clamp01(1f - ph / 0.18f) + Mathf.Clamp01((ph - 0.9f) / 0.1f);   // 뛰기 직전·직후
            body.localPosition = new Vector3(0, up * 0.26f * scale * walkW, 0);
            body.localScale = new Vector3(body.localScale.x * (1f + land * 0.07f * walkW), body.localScale.y * (1f - land * 0.08f * walkW), 1);
            body.localRotation = Quaternion.identity;
            shadow.transform.localScale = shadowScale * (1f - up * 0.35f * walkW);
        }

        /// <summary>11-11 드럼통(Effect=Blast): 쓰러진 자리에서 펑 — 주변 좀비에게 이 좀비 최대 체력 x Drum_Blast_Mul (넉백 없음)</summary>
        void Blast()
        {
            float rad = Tables.Cf("Drum_Blast_Radius");
            if (rad <= 0 || GameManager.I == null) return;
            Vector2 c = Center;
            Fx.I?.Boom(c, rad);
            double dmg = maxHp * Tables.C("Drum_Blast_Mul", 3);
            blastBuf.Clear(); blastBuf.AddRange(All);
            foreach (var t in blastBuf)
                if (t != this && t is Zombie && t.Alive && (t.Center - c).magnitude <= rad + t.radius)
                    GameManager.I.Damage(t, dmg, c, 1, false, GameManager.SrcExplode);
            blastBuf.Clear();
        }

        /// <summary>11-24 도전 던전 결함 "좀비들이 화면 밖으로 나감": 제자리 좀비(던전)는 화면 오른쪽 끝 안쪽까지만 밀림.
        /// Field.Clamp 의 오른쪽 한계는 좀비가 나오는 화면 밖 자리(+1.6칸)라, 걸어 돌아오지 않는 던전 좀비는 계속 맞으면 밖으로 밀려 나간 채 남았음</summary>
        /// 12-01 4차 의견 "도전이나 다른 던전에서 몬스터들이 화면밖으로 나가지 않게": 모든 던전 좀비 — 제자리 좀비(도전 · 보스 · 친구 · 균열 보스)뿐 아니라 걸어오는 좀비(균열 · 생존)도
        ///   화면에 한 번 들어온 뒤엔 좌우 화면 끝 안쪽(그림 반 너비, 최소 StandEdge)에 머묾. 밀치기 · 무리 겹침 · 쓰러질 때 모두
        Vector2 KeepIn(Vector2 p)
        {
            if (!KeepMode) return p;
            float e = Mathf.Max(StandEdge, halfW), w = Field.I.ViewHalfW;
            if (!entered && (standStill || p.x <= w - e)) entered = true;
            if (!entered) return p;
            p.x = Mathf.Clamp(p.x, -w + e, w - e);
            return p;
        }
        /// <summary>화면 안에 가두는 판 = 스테이지가 아닌 던전 (스테이지 좀비는 화면 밖에서 줄지어 기다림) · 시험 표적(제자리)은 스테이지에서도</summary>
        bool KeepMode => standStill || GameManager.I != null && GameManager.I.mode != GameManager.Mode.Stage;
        void KeepScreen()
        {
            if (!KeepMode) return;
            Vector2 p = transform.position, q = KeepIn(p);
            if (q != p) transform.position = new Vector3(q.x, q.y, transform.position.z);
        }
        public const float StandEdge = 0.8f;   // = Field.RandomRoad 의 가장 먼 자리 (화면 끝 - 0.8)

        public override void Hit(double dmg, Vector2 from, bool knock = true)
        {
            if (dead) return;
            hp -= dmg;
            hitT = HitTime;
            // 11-04: 계속 맞아도(레이저·속사) 하얗게 덮이지 않게 — 번쩍임은 0.14초(보스 0.22초)에 한 번
            if (flashCool <= 0) { flashT = FlashTime; flashCool = isBoss ? 0.22f : 0.14f; }
            if (!isBoss && knock) this.knock = (Pos - from).normalized * 1.1f * Tactics.KnockMul * runKnock;   // 11-20 근접 제압 넉백 · 12-01 생존 넉백
            Fx.I?.Damage(Center + Random.insideUnitCircle * 0.25f, dmg, isBoss, this);
            if (hp <= 0) Die(from, knock);
            else { AudioManager.Play(AudioManager.Sfx.Hit); ShowBar(isBoss); }
        }

        /// <summary>기어 다니는 좀비(crawler·bucket) — 뼈대 종류 crawl</summary>
        public bool IsCrawler => rig ? rig.data.kind == "crawl" : row != null && (row.id == "crawler" || row.id == "bucket");

        void Die(Vector2 from, bool push = true)
        {
            dead = true;
            hp = 0;
            HideBar();
            if (frostSr) frostSr.enabled = false;
            sr.sprite = f[Art.ZDie];
            sr.color = Art.TintColor(tint);
            blastPending = row != null && row.Blast;
            if (sm != null) { if (sm.bubble) sm.bubble.enabled = false; if (sm.ring) sm.ring.enabled = false; }
            ShowRig(false);
            if (shaderFlash) { flashT = FlashTime; if (rig) Art.SetFlash(rig.sr, 0); }
            fallFrom = 0.35f * scale;
            knock = push ? (Pos - from).normalized * (isBoss ? 0.5f : 1.8f) : Vector2.zero;   // 미사일로 죽으면 밀리지 않고 그 자리에 쓰러짐
            // 죽기 그림은 머리가 오른쪽. 서 있는 좀비 = 맞은 쪽 반대로 벌러덩 · 기어 다니는 좀비 = 돌아서지 않고 그 자리에 엎어짐(분대 쪽)
            if (IsCrawler) dir = -1;
            else dir = (Pos - from).x > 0 ? 1 : -1;
            sr.flipX = flash.flipX = dir < 0;
            AudioManager.Play(isBoss ? AudioManager.Sfx.BossDead : AudioManager.Sfx.Dead);
            GameManager.I?.OnTargetDead(this);
        }
    }
}
