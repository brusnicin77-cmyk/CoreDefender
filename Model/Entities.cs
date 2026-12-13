using System;

namespace CoreDefender.Model
{
    public class ExperienceOrb
    {
        public Vector2 Position { get; set; }
        public int Value { get; }
        public float Radius { get; } = 6f;
        public bool IsCollected { get; set; }

        public ExperienceOrb(Vector2 pos, int value)
        {
            Position = new Vector2(pos.X, pos.Y);
            Value = value;
        }

        public void Update(Vector2 playerPos, float magnetRadius)
        {
            float dist = Position.DistanceTo(playerPos);
            if (dist < magnetRadius)
            {
                var dir = new Vector2(playerPos.X - Position.X, playerPos.Y - Position.Y).Normalize();
                Position.X += dir.X * 7.5f;
                Position.Y += dir.Y * 7.5f;
            }
        }
    }

    public class Particle
    {
        public Vector2 Position { get; set; }
        public Vector2 Velocity { get; set; }
        public int Life { get; set; }
        public int MaxLife { get; }
        public float Size { get; }
        public int ColorType { get; }

        public Particle(Vector2 pos, Vector2 vel, int life, float size, int colorType)
        {
            Position = new Vector2(pos.X, pos.Y);
            Velocity = vel;
            Life = life;
            MaxLife = life;
            Size = size;
            ColorType = colorType;
        }

        public void Update()
        {
            Position.X += Velocity.X;
            Position.Y += Velocity.Y;
            Velocity.X *= 0.94f;
            Velocity.Y *= 0.94f;
            Life--;
        }
    }

    public class Upgrade
    {
        public string Title { get; }
        public string Description { get; }
        public Action<GameWorld> Apply { get; }

        public Upgrade(string title, string description, Action<GameWorld> apply)
        {
            Title = title;
            Description = description;
            Apply = apply;
        }
    }
}