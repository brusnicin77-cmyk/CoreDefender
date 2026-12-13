using System;

namespace CoreDefender.Model
{
    public class Bullet
    {
        public Vector2 Position { get; set; }
        public Vector2 Velocity { get; set; }
        public float Radius { get; set; } = 8.5f;
        public int Damage { get; set; }
        public bool IsDead { get; set; }

        public Bullet(Vector2 startPos, float angle, int damage, float speed = 13f)
        {
            Position = new Vector2(startPos.X, startPos.Y);
            Velocity = new Vector2((float)Math.Cos(angle) * speed, (float)Math.Sin(angle) * speed);
            Damage = damage;
        }

        public void Update(int screenWidth, int screenHeight)
        {
            Position.X += Velocity.X;
            Position.Y += Velocity.Y;

            if (Position.X < -20 || Position.X > screenWidth + 20 ||
                Position.Y < -20 || Position.Y > screenHeight + 20)
            {
                IsDead = true;
            }
        }
    }
}