using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using CoreDefender.Model;
using Timer = System.Windows.Forms.Timer;

namespace CoreDefender
{
    public partial class Form1 : Form
    {
        private GameWorld world;
        private Timer gameTimer;
        private readonly HashSet<Keys> pressedKeys = new HashSet<Keys>();
        private Point mousePos;
        private bool isMouseDown;
        private float animTime = 0f;
        private bool isPlayerMoving = false;

        private readonly List<(float X, float Y, float Size, float Depth, int Alpha)> stars = new();

        private Rectangle startButtonRect;
        private Rectangle resumeButtonRect;
        private Rectangle menuButtonRect;
        private Rectangle[] upgradeCardRects = new Rectangle[3];

        public Form1()
        {
            InitializeComponent();
            SoundFX.Init();
            this.DoubleBuffered = true;
            this.Text = "Core Defender";
            this.ClientSize = new Size(1000, 800);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(10, 12, 22);

            InitStars();
            world = new GameWorld(this.ClientSize.Width, this.ClientSize.Height);
            InitUiLayout();

            gameTimer = new Timer { Interval = 16 };
            gameTimer.Tick += GameLoop;
            gameTimer.Start();

            this.KeyDown += OnKeyDown;
            this.KeyUp += (s, e) => pressedKeys.Remove(e.KeyCode);
            this.MouseMove += (s, e) => mousePos = e.Location;
            this.MouseDown += OnMouseDown;
            this.MouseUp += (s, e) => { if (e.Button == MouseButtons.Left) isMouseDown = false; };
        }

        private void InitStars()
        {
            var rng = new Random(42);
            for (int i = 0; i < 90; i++)
            {
                stars.Add((
                    rng.Next(0, 1000),
                    rng.Next(0, 800),
                    (float)(rng.NextDouble() * 2.0 + 0.8),
                    (float)(rng.NextDouble() * 0.04 + 0.01),
                    rng.Next(70, 210)
                ));
            }
        }

        private void InitUiLayout()
        {
            startButtonRect = new Rectangle(ClientSize.Width / 2 - 140, ClientSize.Height / 2 + 55, 280, 56);
            resumeButtonRect = new Rectangle(ClientSize.Width / 2 - 140, ClientSize.Height / 2 - 10, 280, 52);
            menuButtonRect = new Rectangle(ClientSize.Width / 2 - 140, ClientSize.Height / 2 + 58, 280, 52);

            int cardWidth = 250;
            int cardHeight = 190;
            int gap = 28;
            int totalWidth = cardWidth * 3 + gap * 2;
            int startX = (ClientSize.Width - totalWidth) / 2;
            int startY = ClientSize.Height / 2 - 70;

            for (int i = 0; i < 3; i++)
            {
                upgradeCardRects[i] = new Rectangle(startX + i * (cardWidth + gap), startY, cardWidth, cardHeight);
            }
        }

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                if (world.State == GameState.Playing || world.State == GameState.Paused)
                {
                    SoundFX.PlayClick();
                    pressedKeys.Clear();
                    isMouseDown = false;
                    world.TogglePause();
                }
                return;
            }

            pressedKeys.Add(e.KeyCode);

            if (e.KeyCode == Keys.M)
            {
                SoundFX.IsMuted = !SoundFX.IsMuted;
            }

            if (world.State == GameState.LevelUp)
            {
                if (e.KeyCode == Keys.D1) { SoundFX.PlayClick(); world.ApplyUpgrade(0); }
                if (e.KeyCode == Keys.D2) { SoundFX.PlayClick(); world.ApplyUpgrade(1); }
                if (e.KeyCode == Keys.D3) { SoundFX.PlayClick(); world.ApplyUpgrade(2); }
            }
            else if ((world.State == GameState.Menu || world.State == GameState.GameOver) && e.KeyCode == Keys.Enter)
            {
                SoundFX.PlayClick();
                pressedKeys.Clear();
                world.StartNewGame();
            }
        }

        private void OnMouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            isMouseDown = true;

            if (world.State == GameState.Menu || world.State == GameState.GameOver)
            {
                if (startButtonRect.Contains(e.Location))
                {
                    SoundFX.PlayClick();
                    pressedKeys.Clear();
                    isMouseDown = false;
                    world.StartNewGame();
                }
            }
            else if (world.State == GameState.Paused)
            {
                if (resumeButtonRect.Contains(e.Location))
                {
                    SoundFX.PlayClick();
                    pressedKeys.Clear();
                    isMouseDown = false;
                    world.TogglePause();
                }
                else if (menuButtonRect.Contains(e.Location))
                {
                    SoundFX.PlayClick();
                    pressedKeys.Clear();
                    isMouseDown = false;
                    world.ReturnToMenu();
                }
            }
            else if (world.State == GameState.LevelUp)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (upgradeCardRects[i].Contains(e.Location))
                    {
                        SoundFX.PlayClick();
                        isMouseDown = false;
                        world.ApplyUpgrade(i);
                        break;
                    }
                }
            }
        }

        private void GameLoop(object? sender, EventArgs e)
        {
            if (world.State != GameState.Paused)
                animTime += 0.05f;

            Vector2 moveDir = new Vector2(0, 0);
            if (pressedKeys.Contains(Keys.W)) moveDir.Y -= 1;
            if (pressedKeys.Contains(Keys.S)) moveDir.Y += 1;
            if (pressedKeys.Contains(Keys.A)) moveDir.X -= 1;
            if (pressedKeys.Contains(Keys.D)) moveDir.X += 1;

            isPlayerMoving = world.State == GameState.Playing && moveDir.Length() > 0;
            world.Update(moveDir, new Vector2(mousePos.X, mousePos.Y), isMouseDown);

            if (world.GameOverThisTick)
                SoundFX.PlayGameOver();
            else if (world.LeveledUpThisTick)
                SoundFX.PlayLevelUp();
            else if (world.CoreDamagedThisTick)
                SoundFX.PlayCoreHit();
            else if (world.EnemyKilledThisTick)
                SoundFX.PlayPop();
            else if (world.OrbCollectedThisTick)
                SoundFX.PlayPickup();
            else if (world.ShotFiredThisTick)
                SoundFX.PlayShoot();

            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            DrawBackground(g);

            if (world.State == GameState.Menu)
            {
                DrawCore(g);
                DrawMenuOverlay(g, "CORE DEFENDER",
                    "Защищай энергетическое Ядро от волн кибер-противников.\nWASD — маневрирование   |   Мышь — огонь   |   Esc — пауза   |   M — звук",
                    "ЗАПУСТИТЬ СИСТЕМУ");
                return;
            }

            DrawMagnetField(g);
            DrawOrbs(g);
            DrawCore(g);
            DrawParticles(g);
            DrawBullets(g);
            DrawEnemies(g);
            DrawPlayer(g);
            DrawHUD(g);

            if (world.State == GameState.Paused)
            {
                DrawPauseOverlay(g);
            }
            else if (world.State == GameState.LevelUp)
            {
                DrawLevelUpOverlay(g);
            }
            else if (world.State == GameState.GameOver)
            {
                DrawMenuOverlay(g, "СИСТЕМА РАЗРУШЕНА",
                    $"Итоговый счет: {world.Score}   •   Волна: {world.Spawner.Wave}   •   Уровень: {world.Level}",
                    "ПЕРЕЗАПУСК");
            }
        }

        private void DrawBackground(Graphics g)
        {
            using (GraphicsPath bgPath = new GraphicsPath())
            {
                bgPath.AddEllipse(-150, -150, ClientSize.Width + 300, ClientSize.Height + 300);
                using PathGradientBrush pgb = new PathGradientBrush(bgPath)
                {
                    CenterColor = Color.FromArgb(22, 28, 48),
                    SurroundColors = new[] { Color.FromArgb(9, 11, 20) }
                };
                g.FillRectangle(pgb, 0, 0, ClientSize.Width, ClientSize.Height);
            }

            float offsetX = (world.Player.Position.X - ClientSize.Width / 2f);
            float offsetY = (world.Player.Position.Y - ClientSize.Height / 2f);

            foreach (var star in stars)
            {
                float sx = (star.X - offsetX * star.Depth + ClientSize.Width) % ClientSize.Width;
                float sy = (star.Y - offsetY * star.Depth + ClientSize.Height) % ClientSize.Height;
                int twinkle = Math.Clamp(star.Alpha + (int)(Math.Sin(animTime * 2 + star.X) * 35), 30, 255);
                using SolidBrush sb = new SolidBrush(Color.FromArgb(twinkle, 180, 210, 255));
                g.FillEllipse(sb, sx, sy, star.Size, star.Size);
            }

            using Pen minorGrid = new Pen(Color.FromArgb(18, 80, 140, 200), 1);
            using Pen majorGrid = new Pen(Color.FromArgb(32, 0, 210, 255), 1);

            int step = 50;
            for (int x = 0; x <= ClientSize.Width; x += step)
                g.DrawLine(x % 200 == 0 ? majorGrid : minorGrid, x, 0, x, ClientSize.Height);

            for (int y = 0; y <= ClientSize.Height; y += step)
                g.DrawLine(y % 200 == 0 ? majorGrid : minorGrid, 0, y, ClientSize.Width, y);
        }

        private void DrawMagnetField(Graphics g)
        {
            float mr = world.Player.MagnetRadius;
            using Pen magnetPen = new Pen(Color.FromArgb(22, 0, 255, 200), 1.5f)
            {
                DashStyle = DashStyle.Dash
            };
            g.DrawEllipse(magnetPen,
                world.Player.Position.X - mr,
                world.Player.Position.Y - mr,
                mr * 2, mr * 2);
        }

        private void DrawCore(Graphics g)
        {
            float r = world.CoreRadius;
            float cx = world.CorePosition.X;
            float cy = world.CorePosition.Y;
            float pulse = (float)Math.Sin(animTime * 2.5f) * 3f;

            float glowR = r + 34 + pulse;
            using (GraphicsPath glowPath = new GraphicsPath())
            {
                glowPath.AddEllipse(cx - glowR, cy - glowR, glowR * 2, glowR * 2);
                using PathGradientBrush pgb = new PathGradientBrush(glowPath)
                {
                    CenterColor = Color.FromArgb(110, 0, 210, 255),
                    SurroundColors = new[] { Color.FromArgb(0, 0, 120, 255) }
                };
                g.FillEllipse(pgb, cx - glowR, cy - glowR, glowR * 2, glowR * 2);
            }

            var state = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform(animTime * 25f);
            using Pen arcPen = new Pen(Color.FromArgb(180, 0, 240, 255), 3f);
            float ringR = r + 10;
            for (int i = 0; i < 4; i++)
            {
                g.DrawArc(arcPen, -ringR, -ringR, ringR * 2, ringR * 2, i * 90 + 12, 66);
            }
            g.Restore(state);

            using (GraphicsPath corePath = new GraphicsPath())
            {
                corePath.AddEllipse(cx - r, cy - r, r * 2, r * 2);
                using PathGradientBrush coreBrush = new PathGradientBrush(corePath)
                {
                    CenterPoint = new PointF(cx - r * 0.25f, cy - r * 0.25f),
                    CenterColor = Color.FromArgb(220, 250, 255),
                    SurroundColors = new[] { Color.FromArgb(0, 130, 220) }
                };
                g.FillEllipse(coreBrush, cx - r, cy - r, r * 2, r * 2);
            }

            using Pen innerRing = new Pen(Color.FromArgb(210, 255, 255, 255), 2f);
            g.DrawEllipse(innerRing, cx - r + 4, cy - r + 4, (r - 4) * 2, (r - 4) * 2);
        }

        private void DrawPlayer(Graphics g)
        {
            var state = g.Save();
            g.TranslateTransform(world.Player.Position.X, world.Player.Position.Y);
            g.RotateTransform(world.Player.Angle * 180f / (float)Math.PI);

            float r = world.Player.Radius;

            if (isPlayerMoving)
            {
                float flameLen = r + 10 + (float)Math.Sin(animTime * 15f) * 5f;
                PointF[] flame =
                {
                    new PointF(-r + 2, -6),
                    new PointF(-flameLen, 0),
                    new PointF(-r + 2, 6)
                };
                using SolidBrush flameBrush = new SolidBrush(Color.FromArgb(200, 0, 255, 190));
                g.FillPolygon(flameBrush, flame);
            }

            using SolidBrush shipGlow = new SolidBrush(Color.FromArgb(35, 50, 255, 140));
            g.FillEllipse(shipGlow, -r - 8, -r - 8, (r + 8) * 2, (r + 8) * 2);

            using SolidBrush gunMetal = new SolidBrush(Color.FromArgb(190, 210, 230));
            using Pen gunBorder = new Pen(Color.FromArgb(40, 60, 80), 1.5f);

            if (world.Player.MultiShot == 1)
            {
                g.FillRectangle(gunMetal, 2, -4.5f, r + 10, 9);
                g.DrawRectangle(gunBorder, 2, -4.5f, r + 10, 9);
            }
            else
            {
                g.FillRectangle(gunMetal, 2, -9f, r + 9, 6);
                g.DrawRectangle(gunBorder, 2, -9f, r + 9, 6);
                g.FillRectangle(gunMetal, 2, 3f, r + 9, 6);
                g.DrawRectangle(gunBorder, 2, 3f, r + 9, 6);
            }

            PointF[] hull =
            {
                new PointF(r + 3, 0),
                new PointF(-r * 0.4f, -r),
                new PointF(-r, -r * 0.55f),
                new PointF(-r * 0.7f, 0),
                new PointF(-r, r * 0.55f),
                new PointF(-r * 0.4f, r)
            };

            using (LinearGradientBrush hullBrush = new LinearGradientBrush(
                new PointF(-r, -r), new PointF(r, r),
                Color.FromArgb(60, 240, 140), Color.FromArgb(15, 140, 85)))
            {
                g.FillPolygon(hullBrush, hull);
            }

            using Pen hullEdge = new Pen(Color.FromArgb(200, 255, 220), 2f);
            g.DrawPolygon(hullEdge, hull);

            g.FillEllipse(Brushes.White, -5, -5, 10, 10);
            using Pen cockpitPen = new Pen(Color.FromArgb(0, 220, 180), 2f);
            g.DrawEllipse(cockpitPen, -6, -6, 12, 12);

            g.Restore(state);
        }

        private void DrawBullets(Graphics g)
        {
            foreach (var b in world.Bullets)
            {
                using Pen trailPen = new Pen(Color.FromArgb(130, 255, 215, 0), b.Radius * 1.6f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                g.DrawLine(trailPen,
                    b.Position.X - b.Velocity.X * 1.4f,
                    b.Position.Y - b.Velocity.Y * 1.4f,
                    b.Position.X,
                    b.Position.Y);

                float r = b.Radius;
                g.FillEllipse(Brushes.Gold, b.Position.X - r, b.Position.Y - r, r * 2, r * 2);
                g.FillEllipse(Brushes.White, b.Position.X - r * 0.5f, b.Position.Y - r * 0.5f, r, r);
            }
        }

        private void DrawEnemies(Graphics g)
        {
            foreach (var enemy in world.Enemies)
            {
                var state = g.Save();
                g.TranslateTransform(enemy.Position.X, enemy.Position.Y);
                g.RotateTransform(enemy.Angle * 180f / (float)Math.PI);

                float r = enemy.Radius;

                if (enemy.Type == EnemyType.Drone)
                {
                    using SolidBrush glow = new SolidBrush(Color.FromArgb(40, 255, 40, 80));
                    g.FillEllipse(glow, -r - 6, -r - 6, (r + 6) * 2, (r + 6) * 2);

                    PointF[] ship =
                    {
                        new PointF(r + 2, 0),
                        new PointF(-r, -r * 0.9f),
                        new PointF(-r * 0.55f, 0),
                        new PointF(-r, r * 0.9f)
                    };
                    using LinearGradientBrush br = new LinearGradientBrush(
                        new PointF(-r, -r), new PointF(r, r),
                        Color.FromArgb(255, 65, 95), Color.FromArgb(160, 15, 40));
                    g.FillPolygon(br, ship);

                    using Pen edge = new Pen(Color.FromArgb(255, 190, 200), 1.6f);
                    g.DrawPolygon(edge, ship);

                    g.FillEllipse(Brushes.Yellow, -2, -3, 6, 6);
                }
                else if (enemy.Type == EnemyType.Tank)
                {
                    using SolidBrush glow = new SolidBrush(Color.FromArgb(40, 255, 140, 0));
                    g.FillEllipse(glow, -r - 7, -r - 7, (r + 7) * 2, (r + 7) * 2);

                    using SolidBrush trackBrush = new SolidBrush(Color.FromArgb(45, 48, 62));
                    g.FillRectangle(trackBrush, -r * 0.9f, -r - 3, r * 1.8f, 5);
                    g.FillRectangle(trackBrush, -r * 0.9f, r - 2, r * 1.8f, 5);

                    float c = r * 0.35f;
                    PointF[] hull =
                    {
                        new PointF(-r + c, -r), new PointF(r - c, -r),
                        new PointF(r, -r + c),  new PointF(r, r - c),
                        new PointF(r - c, r),   new PointF(-r + c, r),
                        new PointF(-r, r - c),  new PointF(-r, -r + c)
                    };

                    using LinearGradientBrush tankBr = new LinearGradientBrush(
                        new PointF(-r, -r), new PointF(r, r),
                        Color.FromArgb(255, 155, 30), Color.FromArgb(180, 75, 10));
                    g.FillPolygon(tankBr, hull);

                    using Pen tankEdge = new Pen(Color.FromArgb(255, 225, 170), 1.8f);
                    g.DrawPolygon(tankEdge, hull);

                    g.FillRectangle(Brushes.OrangeRed, 0, -3.5f, r + 5, 7);
                    g.FillEllipse(Brushes.Gold, -r * 0.45f, -r * 0.45f, r * 0.9f, r * 0.9f);
                    g.DrawEllipse(Pens.White, -r * 0.45f, -r * 0.45f, r * 0.9f, r * 0.9f);
                }
                else
                {
                    using SolidBrush glow = new SolidBrush(Color.FromArgb(50, 190, 60, 255));
                    g.FillEllipse(glow, -r - 10, -r - 10, (r + 10) * 2, (r + 10) * 2);

                    PointF[] hex = new PointF[6];
                    for (int i = 0; i < 6; i++)
                    {
                        double a = Math.PI / 3 * i;
                        hex[i] = new PointF((float)Math.Cos(a) * r, (float)Math.Sin(a) * r);
                    }

                    using LinearGradientBrush heavyBr = new LinearGradientBrush(
                        new PointF(-r, -r), new PointF(r, r),
                        Color.FromArgb(195, 80, 255), Color.FromArgb(95, 25, 150));
                    g.FillPolygon(heavyBr, hex);

                    using Pen heavyEdge = new Pen(Color.FromArgb(240, 190, 255), 2.5f);
                    g.DrawPolygon(heavyEdge, hex);

                    using Pen innerHexPen = new Pen(Color.FromArgb(150, 255, 255, 255), 1.5f);
                    g.DrawEllipse(innerHexPen, -r * 0.6f, -r * 0.6f, r * 1.2f, r * 1.2f);
                    g.FillEllipse(Brushes.Magenta, -7, -7, 14, 14);
                    g.FillEllipse(Brushes.White, -3, -3, 6, 6);
                }

                g.Restore(state);

                if (enemy.Hp < enemy.MaxHp)
                {
                    float barW = r * 2.1f;
                    float barH = 5f;
                    float bx = enemy.Position.X - barW / 2f;
                    float by = enemy.Position.Y - r - 13f;
                    float hpRatio = Math.Max(0, (float)enemy.Hp / enemy.MaxHp);

                    using SolidBrush bgBar = new SolidBrush(Color.FromArgb(180, 20, 20, 30));
                    g.FillRectangle(bgBar, bx - 1, by - 1, barW + 2, barH + 2);

                    Color hpCol = hpRatio > 0.5f ? Color.FromArgb(60, 255, 140) :
                                  hpRatio > 0.25f ? Color.Gold : Color.Crimson;
                    using SolidBrush hpBrush = new SolidBrush(hpCol);
                    g.FillRectangle(hpBrush, bx, by, barW * hpRatio, barH);
                }
            }
        }

        private void DrawOrbs(Graphics g)
        {
            float pulse = (float)Math.Sin(animTime * 4f) * 2f;
            foreach (var orb in world.Orbs)
            {
                float r = orb.Radius;
                using SolidBrush halo = new SolidBrush(Color.FromArgb(55, 0, 255, 210));
                g.FillEllipse(halo, orb.Position.X - r - 5 - pulse / 2, orb.Position.Y - r - 5 - pulse / 2,
                    (r + 5) * 2 + pulse, (r + 5) * 2 + pulse);

                g.FillEllipse(Brushes.Aquamarine, orb.Position.X - r, orb.Position.Y - r, r * 2, r * 2);
                g.FillEllipse(Brushes.White, orb.Position.X - r * 0.4f, orb.Position.Y - r * 0.4f, r * 0.8f, r * 0.8f);
            }
        }

        private void DrawParticles(Graphics g)
        {
            foreach (var p in world.Particles)
            {
                int alpha = Math.Clamp((int)(255f * p.Life / p.MaxLife), 0, 255);
                Color baseCol = p.ColorType == 1 ? Color.FromArgb(255, 60, 90) :
                               (p.ColorType == 2 ? Color.Gold : Color.FromArgb(255, 160, 40));

                using SolidBrush glow = new SolidBrush(Color.FromArgb(alpha / 3, baseCol));
                g.FillEllipse(glow, p.Position.X - p.Size, p.Position.Y - p.Size, p.Size * 2, p.Size * 2);

                using SolidBrush core = new SolidBrush(Color.FromArgb(alpha, baseCol));
                g.FillEllipse(core, p.Position.X - p.Size / 2, p.Position.Y - p.Size / 2, p.Size, p.Size);
            }
        }

        private void DrawHUD(Graphics g)
        {
            using (LinearGradientBrush panelBrush = new LinearGradientBrush(
                new Rectangle(0, 0, ClientSize.Width, 56),
                Color.FromArgb(230, 14, 18, 32), Color.FromArgb(190, 10, 14, 24), 90f))
            {
                g.FillRectangle(panelBrush, 0, 0, ClientSize.Width, 56);
            }

            using Pen bottomLine = new Pen(Color.FromArgb(120, 0, 210, 255), 1.5f);
            g.DrawLine(bottomLine, 0, 56, ClientSize.Width, 56);

            using Font labelFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            using Font valueFont = new Font("Segoe UI", 11f, FontStyle.Bold);

            g.DrawString("ПРОЧНОСТЬ ЯДРА", labelFont, Brushes.DeepSkyBlue, 20, 9);
            DrawProgressBar(g, 20, 30, 210, 14, (float)world.CoreHp / world.CoreMaxHp,
                Color.FromArgb(0, 160, 255), Color.FromArgb(0, 240, 255));
            g.DrawString($"{world.CoreHp}/{world.CoreMaxHp}", labelFont, Brushes.White, 238, 28);

            g.DrawString($"УРОВЕНЬ {world.Level}", labelFont, Brushes.Aquamarine, 340, 9);
            DrawProgressBar(g, 340, 30, 230, 14, (float)world.Xp / world.XpToNextLevel,
                Color.FromArgb(0, 180, 140), Color.FromArgb(80, 255, 210));
            g.DrawString($"{world.Xp}/{world.XpToNextLevel} XP", labelFont, Brushes.LightGray, 578, 28);

            g.DrawString("ВОЛНА", labelFont, Brushes.LightSteelBlue, 695, 9);
            g.DrawString($"{world.Spawner.Wave}", valueFont, Brushes.White, 695, 26);

            g.DrawString("СЧЕТ", labelFont, Brushes.LightSteelBlue, 785, 9);
            g.DrawString($"{world.Score:N0}", valueFont, Brushes.Gold, 785, 26);

            g.DrawString("ЗВУК [M]", labelFont, Brushes.LightSteelBlue, 895, 9);
            g.DrawString(SoundFX.IsMuted ? "ВЫКЛ" : "ВКЛ", valueFont,
                SoundFX.IsMuted ? Brushes.Coral : Brushes.Aquamarine, 895, 26);
        }

        private void DrawProgressBar(Graphics g, float x, float y, float w, float h, float pct, Color c1, Color c2)
        {
            pct = Math.Clamp(pct, 0f, 1f);
            using SolidBrush bg = new SolidBrush(Color.FromArgb(30, 38, 58));
            using Pen border = new Pen(Color.FromArgb(90, 130, 170), 1f);
            g.FillRectangle(bg, x, y, w, h);

            if (pct > 0.01f)
            {
                using LinearGradientBrush fill = new LinearGradientBrush(
                    new RectangleF(x, y, w, h), c1, c2, 0f);
                g.FillRectangle(fill, x + 1, y + 1, (w - 2) * pct, h - 2);
            }
            g.DrawRectangle(border, x, y, w, h);
        }

        private void DrawPauseOverlay(Graphics g)
        {
            using SolidBrush dim = new SolidBrush(Color.FromArgb(185, 8, 10, 18));
            g.FillRectangle(dim, 0, 0, ClientSize.Width, ClientSize.Height);

            Rectangle panel = new Rectangle(ClientSize.Width / 2 - 240, ClientSize.Height / 2 - 150, 480, 290);
            using (LinearGradientBrush panelBg = new LinearGradientBrush(panel,
                Color.FromArgb(240, 18, 24, 42), Color.FromArgb(240, 12, 16, 28), 90f))
            {
                g.FillRectangle(panelBg, panel);
            }
            using Pen panelBorder = new Pen(Color.FromArgb(140, 0, 210, 255), 2f);
            g.DrawRectangle(panelBorder, panel);

            using Font titleFont = new Font("Segoe UI", 26, FontStyle.Bold);
            using Font subFont = new Font("Segoe UI", 10.5f, FontStyle.Regular);
            using Font btnFont = new Font("Segoe UI", 12, FontStyle.Bold);

            StringFormat centerFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            g.DrawString("ПАУЗА", titleFont, Brushes.DeepSkyBlue,
                new Rectangle(panel.X, panel.Y + 24, panel.Width, 45), centerFmt);
            g.DrawString("Нажмите Esc, чтобы вернуться в бой", subFont, Brushes.LightSteelBlue,
                new Rectangle(panel.X + 20, panel.Y + 75, panel.Width - 40, 30), centerFmt);

            DrawButton(g, resumeButtonRect, "ПРОДОЛЖИТЬ", btnFont, centerFmt, true);
            DrawButton(g, menuButtonRect, "В ГЛАВНОЕ МЕНЮ", btnFont, centerFmt, false);
        }

        private void DrawButton(Graphics g, Rectangle rect, string text, Font font, StringFormat fmt, bool primary)
        {
            bool hover = rect.Contains(mousePos);
            if (hover)
            {
                using SolidBrush glow = new SolidBrush(Color.FromArgb(55, 0, 220, 255));
                g.FillRectangle(glow, rect.X - 4, rect.Y - 4, rect.Width + 8, rect.Height + 8);
            }

            Color cTop = primary
                ? (hover ? Color.FromArgb(0, 210, 255) : Color.FromArgb(0, 130, 220))
                : (hover ? Color.FromArgb(50, 65, 95) : Color.FromArgb(30, 38, 58));
            Color cBot = primary
                ? (hover ? Color.FromArgb(0, 150, 230) : Color.FromArgb(0, 90, 180))
                : (hover ? Color.FromArgb(35, 45, 70) : Color.FromArgb(20, 26, 42));

            using LinearGradientBrush bg = new LinearGradientBrush(rect, cTop, cBot, 90f);
            g.FillRectangle(bg, rect);

            using Pen border = new Pen(primary ? Color.White : Color.FromArgb(120, 170, 220), 1.5f);
            g.DrawRectangle(border, rect);
            g.DrawString(text, font, Brushes.White, rect, fmt);
        }

        private void DrawLevelUpOverlay(Graphics g)
        {
            using SolidBrush dim = new SolidBrush(Color.FromArgb(195, 8, 10, 18));
            g.FillRectangle(dim, 0, 0, ClientSize.Width, ClientSize.Height);

            using Font titleFont = new Font("Segoe UI", 21, FontStyle.Bold);
            using Font subFont = new Font("Segoe UI", 10.5f, FontStyle.Regular);
            using Font numFont = new Font("Segoe UI", 11, FontStyle.Bold);
            using Font cardTitleFont = new Font("Segoe UI", 13, FontStyle.Bold);
            using Font cardDescFont = new Font("Segoe UI", 10, FontStyle.Regular);

            StringFormat centerFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            g.DrawString("ПОВЫШЕНИЕ УРОВНЯ", titleFont, Brushes.Aquamarine,
                new Rectangle(0, ClientSize.Height / 2 - 175, ClientSize.Width, 40), centerFmt);
            g.DrawString("Выберите модуль усиления (клик мышью или клавиши 1, 2, 3)", subFont, Brushes.LightSteelBlue,
                new Rectangle(0, ClientSize.Height / 2 - 135, ClientSize.Width, 25), centerFmt);

            for (int i = 0; i < world.CurrentUpgrades.Count; i++)
            {
                Rectangle rect = upgradeCardRects[i];
                bool hover = rect.Contains(mousePos);

                if (hover)
                {
                    using SolidBrush hoverGlow = new SolidBrush(Color.FromArgb(45, 0, 255, 200));
                    g.FillRectangle(hoverGlow, rect.X - 6, rect.Y - 6, rect.Width + 12, rect.Height + 12);
                }

                using LinearGradientBrush cardBg = new LinearGradientBrush(rect,
                    hover ? Color.FromArgb(36, 48, 76) : Color.FromArgb(22, 28, 46),
                    hover ? Color.FromArgb(24, 34, 56) : Color.FromArgb(15, 19, 32), 90f);
                using Pen border = new Pen(hover ? Color.Aquamarine : Color.FromArgb(70, 120, 180), hover ? 2.5f : 1.5f);

                g.FillRectangle(cardBg, rect);
                g.DrawRectangle(border, rect);

                using SolidBrush topAccent = new SolidBrush(hover ? Color.Aquamarine : Color.DeepSkyBlue);
                g.FillRectangle(topAccent, rect.X, rect.Y, rect.Width, 4);

                Rectangle badge = new Rectangle(rect.X + rect.Width / 2 - 18, rect.Y + 18, 36, 26);
                using SolidBrush badgeBg = new SolidBrush(Color.FromArgb(45, 0, 210, 255));
                g.FillRectangle(badgeBg, badge);
                g.DrawRectangle(Pens.DeepSkyBlue, badge);
                g.DrawString($"{i + 1}", numFont, Brushes.Aquamarine, badge, centerFmt);

                var upg = world.CurrentUpgrades[i];
                g.DrawString(upg.Title, cardTitleFont, Brushes.Gold,
                    new Rectangle(rect.X + 12, rect.Y + 55, rect.Width - 24, 45), centerFmt);
                g.DrawString(upg.Description, cardDescFont, Brushes.WhiteSmoke,
                    new Rectangle(rect.X + 16, rect.Y + 105, rect.Width - 32, 65), centerFmt);
            }
        }

        private void DrawMenuOverlay(Graphics g, string title, string subtitle, string buttonText)
        {
            using SolidBrush dim = new SolidBrush(Color.FromArgb(185, 8, 10, 18));
            g.FillRectangle(dim, 0, 0, ClientSize.Width, ClientSize.Height);

            Rectangle panel = new Rectangle(ClientSize.Width / 2 - 310, ClientSize.Height / 2 - 165, 620, 320);
            using (LinearGradientBrush panelBg = new LinearGradientBrush(panel,
                Color.FromArgb(235, 18, 24, 42), Color.FromArgb(235, 12, 16, 28), 90f))
            {
                g.FillRectangle(panelBg, panel);
            }
            using Pen panelBorder = new Pen(Color.FromArgb(130, 0, 210, 255), 2f);в

            using Font titleFont = new Font("Segoe UI", 30, FontStyle.Bold);
            using Font subFont = new Font("Segoe UI", 11.5f, FontStyle.Regular);
            using Font btnFont = new Font("Segoe UI", 13, FontStyle.Bold);

            StringFormat centerFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            g.DrawString(title, titleFont, Brushes.DeepSkyBlue,
                new Rectangle(panel.X, panel.Y + 32, panel.Width, 55), centerFmt);
            g.DrawString(subtitle, subFont, Brushes.LightSteelBlue,
                new Rectangle(panel.X + 20, panel.Y + 95, panel.Width - 40, 85), centerFmt);

            DrawButton(g, startButtonRect, buttonText, btnFont, centerFmt, true);
        }
    }
}