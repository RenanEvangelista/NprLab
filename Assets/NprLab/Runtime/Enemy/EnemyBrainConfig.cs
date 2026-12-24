namespace NprLab.Combat
{
    /// <summary>
    /// One attack in one phase, from the "inimigo" list of fight.json.
    /// For attacks with several hits: UseDistanceM comes from the first line and WaitMs from the last.
    /// </summary>
    public struct EnemyAttackRule
    {
        public ActionId Id;
        public int Phase;            // fase
        public float UseDistanceM;   // distancia_uso_m
        public int WaitMs;           // espera_ms
    }

    /// <summary>Every number EnemyBrain uses. Filled from fight.json by whoever builds the fight.</summary>
    public sealed class EnemyBrainConfig
    {
        public EnemyAttackRule[] Attacks;

        // "sistema" list; the name in the file is on the right.
        public float CircleMinM;     // circulo_min
        public float CircleMaxM;     // circulo_max
        public int ApproachMaxMs;    // aproximacao_max
        public int OffscreenWaitMs;  // fora_tela_espera
        public float MoveSpeed;      // velocidade_inimigo
        public float FloorSizeX;     // piso_x, centred on x = 0
        public float FloorSizeZ;     // piso_z
        public float FloorCenterZ;   // piso_centro_z
    }
}
