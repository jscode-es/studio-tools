namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>
    /// A general-purpose starting point for a new project's layers and collision matrix. It is a suggestion to edit, not a
    /// rule: nothing here belongs to a particular game.
    /// </summary>
    public static class StarterLayers
    {
        public const int Player = 8;
        public const int Enemy = 9;
        public const int Npc = 10;
        public const int Environment = 11;
        public const int Prop = 12;
        public const int Projectile = 13;
        public const int Pickup = 14;
        public const int Trigger = 15;

        public static LayerPresetData Create()
        {
            var data = new LayerPresetData();
            data.Names[Player] = "Player";
            data.Names[Enemy] = "Enemy";
            data.Names[Npc] = "NPC";
            data.Names[Environment] = "Environment";
            data.Names[Prop] = "Prop";
            data.Names[Projectile] = "Projectile";
            data.Names[Pickup] = "Pickup";
            data.Names[Trigger] = "Trigger";

            var matrix = CollisionMatrix.AllCollide();
            matrix.Set(Projectile, Projectile, false);
            matrix.Set(Pickup, Pickup, false);
            matrix.Set(Pickup, Enemy, false);
            matrix.Set(Pickup, Npc, false);
            matrix.Set(Pickup, Projectile, false);
            matrix.Set(Trigger, Trigger, false);
            matrix.Set(Trigger, Environment, false);
            matrix.Set(Trigger, Prop, false);
            matrix.Set(Trigger, Pickup, false);
            data.Matrix = matrix;
            return data;
        }
    }
}
