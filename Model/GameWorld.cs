using System;
using System.Collections.Generic;
using System.Linq;

namespace CoreDefender.Model
{
    public class GameWorld
    {
        private readonly Random rng = new Random();

        public int Width { get; }
        public int Height { get; }
        public GameState State { get; set; } = GameState.Menu;

        public Player Player { get; private set; }
        public Vector2 CorePosition { get; }
        public float CoreRadius { get; } = 36f;
        public int CoreHp { get; set; }
        public int CoreMaxHp { get; set; } = 100;

        public int Score { get; private set; }
        public int Level { get; private set; }
        public int Xp { get; private set; }
        public int XpToNextLevel { get; private set; }

        public List<Bullet> Bullets { get; } = new List<Bullet>();
        public List<Enemy> Enemies { get; } = new List<Enemy>();
        public List<ExperienceOrb> Orbs { get; } = new List<ExperienceOrb>();
        public List<Particle> Particles { get; } = new List<Particle>();
        public List<Upgrade> CurrentUpgrades { get; } = new List<Upgrade>();

        public Spawner Spawner { get; private set; }

        public bool ShotFiredThisTick { get; private set; }
        public bool EnemyKilledThisTick { get; private set; }
        public bool OrbCollectedThisTick { get; private set; }
        public bool CoreDamagedThisTick { get; private set; }
        public bool LeveledUpThisTick { get; private set; }
        public bool GameOverThisTick { get; private set; }

        public GameWorld(int width, int height)
        {
            Width = width;
            Height = height;
            CorePosition = new Vector2(width / 2f, height / 2f);
            ResetData();
        }

        public void StartNewGame()
        {
            ResetData();
            State = GameState.Playing;
        }

        public void TogglePause()
        {
            if (State == GameState.Playing)
                State = GameState.Paused;
            else if (State == GameState.Paused)
                State = GameState.Playing;
        }

        public void ReturnToMenu()
        {
            ResetData();
            State = GameState.Menu;
        }

        private void ResetData()
        {
            Player = new Player(Width / 2f, Height / 2f - 75);
            CoreHp = CoreMaxHp;
            Score = 0;
            Level = 1;
            Xp = 0;
            XpToNextLevel = 60;

            Bullets.Clear();
            Enemies.Clear();
            Orbs.Clear();
            Particles.Clear();
            CurrentUpgrades.Clear();
            Spawner = new Spawner();
        }

        public void Update(Vector2 moveInput, Vector2 mousePos, bool isShooting)
        {
            ShotFiredThisTick = false;
            EnemyKilledThisTick = false;
            OrbCollectedThisTick = false;
            CoreDamagedThisTick = false;
            LeveledUpThisTick = false;
            GameOverThisTick = false;

            if (State != GameState.Playing) return;

            Player.Move(moveInput, Width, Height);
            Player.LookAt(mousePos);

            if (Player.CurrentCooldown > 0)
                Player.CurrentCooldown--;

            if (isShooting && Player.CurrentCooldown <= 0)
            {
                Shoot();
                Player.CurrentCooldown = Player.FireDelay;
                ShotFiredThisTick = true;
            }

            Spawner.Update(this);

            foreach (var b in Bullets) b.Update(Width, Height);
            foreach (var enemy in Enemies) enemy.Update(CorePosition);
            foreach (var orb in Orbs) orb.Update(Player.Position, Player.MagnetRadius);
            foreach (var p in Particles) p.Update();

            HandleCollisions();

            Bullets.RemoveAll(b => b.IsDead);
            Enemies.RemoveAll(e => e.IsDead);
            Orbs.RemoveAll(o => o.IsCollected);
            Particles.RemoveAll(p => p.Life <= 0);

            if (CoreHp <= 0)
            {
                CoreHp = 0;
                State = GameState.GameOver;
                GameOverThisTick = true;
            }
        }

        private void Shoot()
        {
            int count = Player.MultiShot;
            float spread = 0.14f;
            float startAngle = Player.Angle - spread * (count - 1) / 2f;

            for (int i = 0; i < count; i++)
            {
                float angle = startAngle + i * spread;
                Bullets.Add(new Bullet(Player.Position, angle, Player.Damage));
            }
        }

        private void HandleCollisions()
        {
            foreach (var bullet in Bullets)
            {
                if (bullet.IsDead) continue;

                foreach (var enemy in Enemies)
                {
                    if (enemy.IsDead) continue;

                    if (bullet.Position.DistanceTo(enemy.Position) <= bullet.Radius + enemy.Radius)
                    {
                        bullet.IsDead = true;
                        enemy.TakeDamage(bullet.Damage);
                        SpawnExplosion(bullet.Position, 4, 2);

                        if (enemy.IsDead)
                        {
                            Score += enemy.ScoreReward;
                            Orbs.Add(new ExperienceOrb(enemy.Position, enemy.XpReward));
                            SpawnExplosion(enemy.Position, 16, enemy.Type == EnemyType.Heavy ? 1 : 0);
                            EnemyKilledThisTick = true;
                        }
                        break;
                    }
                }
            }

            foreach (var enemy in Enemies)
            {
                if (enemy.IsDead) continue;

                if (enemy.Position.DistanceTo(CorePosition) <= enemy.Radius + CoreRadius)
                {
                    CoreHp -= enemy.CoreDamage;
                    enemy.TakeDamage(9999);
                    SpawnExplosion(enemy.Position, 18, 1);
                    CoreDamagedThisTick = true;
                }
            }

            foreach (var orb in Orbs)
            {
                if (orb.Position.DistanceTo(Player.Position) <= Player.Radius + orb.Radius + 6)
                {
                    orb.IsCollected = true;
                    OrbCollectedThisTick = true;
                    AddExperience(orb.Value);
                }
            }
        }

        private void AddExperience(int amount)
        {
            Xp += amount;
            if (Xp >= XpToNextLevel)
            {
                Xp -= XpToNextLevel;
                Level++;
                XpToNextLevel = (int)(XpToNextLevel * 1.35f);
                GenerateUpgradeChoices();
                State = GameState.LevelUp;
                LeveledUpThisTick = true;
            }
        }

        private void GenerateUpgradeChoices()
        {
            var pool = new List<Upgrade>
            {
                new Upgrade("Усиление калибра", "+10 к урону снарядов", w => w.Player.Damage += 10),
                new Upgrade("Скорострельность", "+20% к скорости стрельбы", w => w.Player.FireDelay = Math.Max(4, w.Player.FireDelay - 2)),
                new Upgrade("Дополнительный ствол", "+1 снаряд при выстреле", w => w.Player.MultiShot = Math.Min(5, w.Player.MultiShot + 1)),
                new Upgrade("Ремонт Ядра", "Восстанавливает 35 HP Ядра", w => w.CoreHp = Math.Min(w.CoreMaxHp, w.CoreHp + 35)),
                new Upgrade("Форсаж двигателей", "+15% к скорости корабля", w => w.Player.Speed += 0.8f),
                new Upgrade("Энергомагнит", "+50% к радиусу сбора опыта", w => w.Player.MagnetRadius += 50f)
            };

            CurrentUpgrades.Clear();
            foreach (var item in pool.OrderBy(_ => rng.Next()).Take(3))
            {
                CurrentUpgrades.Add(item);
            }
        }

        public void ApplyUpgrade(int index)
        {
            if (State != GameState.LevelUp || index < 0 || index >= CurrentUpgrades.Count) return;

            CurrentUpgrades[index].Apply(this);
            State = GameState.Playing;
        }

        private void SpawnExplosion(Vector2 pos, int count, int colorType)
        {
            for (int i = 0; i < count; i++)
            {
                double angle = rng.NextDouble() * Math.PI * 2;
                float speed = (float)(rng.NextDouble() * 4.5 + 1.0);
                var vel = new Vector2((float)Math.Cos(angle) * speed, (float)Math.Sin(angle) * speed);
                Particles.Add(new Particle(pos, vel, rng.Next(15, 30), rng.Next(3, 7), colorType));
            }
        }
    }
}