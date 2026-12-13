using System;

namespace CoreDefender.Model
{
    public class Spawner
    {
        private readonly Random rng = new Random();
        public int Wave { get; private set; } = 1;
        private int enemiesToSpawn;
        private int spawnTimer;
        private int wavePauseTimer;

        public Spawner()
        {
            StartWave(1);
        }

        private void StartWave(int waveNumber)
        {
            Wave = waveNumber;
            enemiesToSpawn = 5 + Wave * 3;
            spawnTimer = 40;
        }

        public void Update(GameWorld world)
        {
            if (enemiesToSpawn <= 0)
            {
                if (world.Enemies.Count == 0)
                {
                    wavePauseTimer++;
                    if (wavePauseTimer >= 90)
                    {
                        wavePauseTimer = 0;
                        StartWave(Wave + 1);
                    }
                }
                return;
            }

            spawnTimer--;
            if (spawnTimer <= 0)
            {
                SpawnSingleEnemy(world);
                enemiesToSpawn--;
                spawnTimer = Math.Max(18, 65 - Wave * 4);
            }
        }

        private void SpawnSingleEnemy(GameWorld world)
        {
            int side = rng.Next(4);
            float x = 0, y = 0;
            int margin = 40;

            switch (side)
            {
                case 0: x = rng.Next(world.Width); y = -margin; break;
                case 1: x = world.Width + margin; y = rng.Next(world.Height); break;
                case 2: x = rng.Next(world.Width); y = world.Height + margin; break;
                case 3: x = -margin; y = rng.Next(world.Height); break;
            }

            int roll = rng.Next(100);
            EnemyType type = EnemyType.Drone;

            if (Wave >= 3 && roll < 15)
                type = EnemyType.Heavy;
            else if (Wave >= 2 && roll < 45)
                type = EnemyType.Tank;

            world.Enemies.Add(new Enemy(type, new Vector2(x, y), Wave - 1));
        }
    }
}