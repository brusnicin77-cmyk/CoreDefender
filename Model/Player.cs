using System;

namespace CoreDefender.Model
{
    public class Player
    {
        public Vector2 Position { get; set; }
        public float Angle { get; set; }
        public float Speed { get; set; } = 5.5f;
        public float Radius { get; set; } = 18f;

        public int Damage { get; set; } = 15;
        public int FireDelay { get; set; } = 12;
        public int CurrentCooldown { get; set; } = 0;
        public int MultiShot { get; set; } = 1;
        public float MagnetRadius { get; set; } = 90f;

        public Player(float x, float y)
        {
            Position = new Vector2(x, y);
        }

        public void Move(Vector2 direction, int screenWidth, int screenHeight)
        {
            var norm = direction.Normalize();
            Position.X = Math.Clamp(Position.X + norm.X * Speed, Radius, screenWidth - Radius);
            Position.Y = Math.Clamp(Position.Y + norm.Y * Speed, Radius + 50, screenHeight - Radius);
        }

        public void LookAt(Vector2 target)
        {
            float dx = target.X - Position.X;
            float dy = target.Y - Position.Y;
            Angle = (float)Math.Atan2(dy, dx);
        }
    }
}