using System;

namespace CoreDefender.Model
{
    public class Enemy
    {
        public EnemyType Type { get; }
        public Vector2 Position { get; set; }
        public float Angle { get; private set; }
        public int Hp { get; private set; }
        public int MaxHp { get; }
        public float Speed { get; }
        public float Radius { get; }
        public int XpReward { get; }
        public int ScoreReward { get; }
        public int CoreDamage { get; }
        public bool IsDead => Hp <= 0;

        public Enemy(EnemyType type, Vector2 startPos, int waveMultiplier)
        {
            Type = type;
            Position = startPos;

            switch (type)
            {
                case EnemyType.Drone:
                    MaxHp = 20 + waveMultiplier * 5;
                    Speed = 2.6f + Math.Min(1.5f, waveMultiplier * 0.1f);
                    Radius = 14f;
                    XpReward = 15;
                    ScoreReward = 10;
                    CoreDamage = 10;
                    break;

                case EnemyType.Tank:
                    MaxHp = 55 + waveMultiplier * 12;
                    Speed = 1.6f + Math.Min(0.8f, waveMultiplier * 0.05f);
                    Radius = 20f;
                    XpReward = 30;
                    ScoreReward = 25;
                    CoreDamage = 20;
                    break;

                case EnemyType.Heavy:
                    MaxHp = 140 + waveMultiplier * 25;
                    Speed = 1.0f;
                    Radius = 28f;
                    XpReward = 70;
                    ScoreReward = 60;
                    CoreDamage = 35;
                    break;
            }
            Hp = MaxHp;
        }

        public void Update(Vector2 corePosition)
        {
            Vector2 dir = new Vector2(corePosition.X - Position.X, corePosition.Y - Position.Y);
            Angle = (float)Math.Atan2(dir.Y, dir.X);
            var norm = dir.Normalize();

            Position.X += norm.X * Speed;
            Position.Y += norm.Y * Speed;
        }

        public void TakeDamage(int amount)
        {
            Hp -= amount;
        }
    }
}