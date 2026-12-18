using System;

namespace BustWars.Core.Config
{
    // Mirror of Config/balance.json. Field names must match the JSON keys exactly
    // (Unity's JsonUtility maps public fields by name). No logic here.

    [Serializable]
    public class BalanceConfig
    {
        public PlayerConfig player = new PlayerConfig();
        public MatchConfig match = new MatchConfig();
        public BustConfig bust = new BustConfig();
        public EconomyConfig economy = new EconomyConfig();
        public WeaponsConfig weapons = new WeaponsConfig();
        public RareItemsConfig rareItems = new RareItemsConfig();
        public ShopConfig shop = new ShopConfig();
        public BuildingConfig building = new BuildingConfig();
        public StructureHpConfig structureHp = new StructureHpConfig();
        public DefensesConfig defenses = new DefensesConfig();
        public CombatConfig combat = new CombatConfig();
        public FeelConfig feel = new FeelConfig();
        public MovementConfig movement = new MovementConfig();
        public ArenaConfig arena = new ArenaConfig();
        public ItemsConfig items = new ItemsConfig();
        public ThrowingConfig throwing = new ThrowingConfig();
        public NetworkConfig network = new NetworkConfig();
    }

    /// <summary>Online play (M2): lobby size, simulation rate and what the host accepts from clients.</summary>
    [Serializable]
    public class NetworkConfig
    {
        public int maxPlayers;          // Steam lobby size: 3v3 at most (GDD formats 1v1, 2v2, 3v3)
        public int tickRate;            // network ticks per second; movement is simulated on ticks online
        public int playerBufferTicks;   // player moves kept in reserve before playing them: hides an uneven connection
        public int itemBufferTicks;     // same for objects moved by the host
        public int playerDrawTicks;     // smoothing of the other players' bodies: low, they are seen where they are
        public float rewindSec;         // a hit counts on a body as the attacker saw it, at most this long ago
        public float rewindToleranceM;  // and at most this far from where it really was
        public float projectileRewindSec; // arrows and throws: the same, for their whole flight
        public float playerSnapM;       // a longer move in one tick is a respawn: shown at once, not as a slide
        public float maxActionReachM;   // a throw or punch must start this close to the player's feet on the host
        public float cooldownToleranceSec; // network jitter allowed on the hand cooldown checked by the host
    }

    /// <summary>Physical objects in the world (M1 steps 4 and 5).</summary>
    [Serializable]
    public class ItemsConfig
    {
        public float pickupRangeM;   // E picks up the object under the crosshair within this distance
        public float pickupAimRadiusM; // an object this close to the line of sight counts as aimed at
        public float pickupNearM;      // or this close to the feet (picking up on the move)
        public float pickupRepeatSec;  // E held: picks up along the way this often
        public float dropForwardM;   // G drops one in front of the player at this distance
        public float dropSpeed;      // m/s: dropped objects slide gently forward
        public float crateMassKg;
        public float plankMassKg;
        public float brickMassKg;
        public float coinMassKg;     // gold coins are light: they pop out of generators and roll a little
    }

    /// <summary>Throwing (M1 step 6).</summary>
    [Serializable]
    public class ThrowingConfig
    {
        public float minSpeed;       // m/s, quick throw (left click)
        public float maxSpeed;       // m/s, fully charged (right click held)
        public float chargeSec;      // time to reach a full charge
        public float spinDegPerSec;  // tumble given to thrown objects, for readability
    }

    /// <summary>Map values (docs/MAP.md).</summary>
    [Serializable]
    public class ArenaConfig
    {
        public float deathHeightY;    // falling below this height (into the void) sends the player back
        public float fallFadeOutSec;  // screen fade to black before the teleport
        public float fallFadeInSec;   // fade back in at the spawn point
        public float launchFlightSec; // launch pad flight time to the central island (GDD section 10)
    }

    [Serializable]
    public class PlayerConfig
    {
        public float maxHp;
        public float regenDelaySec;
        public float regenPerSec;
        public float respawnSec;
        public float respawnInvulnSec;
        public float ragdollSec;
        public bool friendlyDamage;
        public int inventorySlots;
        public int maxStack;
        public bool goldSlot;           // one more slot, for gold only
    }

    [Serializable]
    public class MatchConfig
    {
        public float prepSec;
        public float tensionAtSec;
        public float suddenDeathAtSec;
        public int startPlanksPerPlayer;
        public int startGoldPerPlayer;
        public int defaultTeamSize;     // the lobby starts in 2v2
        public int maxTeamSize;         // 3v3 at most (six spawn points per map)
        public float trainingBustResetSec; // training: a fallen bust stands back up after this
        public float voidCreditSec;     // a fall into the void counts for the last enemy who hit within this time (titles)
        public int endTitlesCount;
        public float tipEverySec;       // tips (connecting, lobby, preparation) change this often
    }

    [Serializable]
    public class BustConfig
    {
        public float fallAngleDeg;
        public float recoverDelaySec;
        public float recoverDegPerSec;
        public float pushBackDegPerSec;
        public float malletTopDeg;
        public float malletBaseDeg;
        public float bombDeg;
        public float bombRangeM;
        public float lightHitDeg;      // thrown crate or brick
        public float batHitDeg;
        public float handHitDeg;
        public float reinforcedFactor;
        public float wedgeFactor;
        public float suddenDeathFactor;
        public float safetyNetResetDeg;
        public float[] moodThresholdsDeg = new float[0];
        public float minHitSpeed;      // m/s: slower objects touching the bust do not tilt it
    }

    [Serializable]
    public class EconomyConfig
    {
        public float baseGenIntervalPerPlayerSec;
        public float baseGenUpgradeFactor;
        public float centerGenSpeedFactor;
        public float tensionGenFactor;
        public float prepGenFactor;      // speed of the base generators during the preparation (the center one waits)
        public float rareSpawnSec;
        public float rareSpawnTensionSec;
        public float coinPickupRadiusM;  // gold is picked up just by walking over it
        public int generatorMaxCoins;    // a generator stops while this many of its coins lie around (performance)
        public float shopRangeM;         // distance to the counter to open the shop and buy
    }

    [Serializable]
    public class WeaponsConfig
    {
        public MeleeWeaponConfig hand = new MeleeWeaponConfig();
        public MeleeWeaponConfig pickaxe = new MeleeWeaponConfig();
        public MeleeWeaponConfig bat = new MeleeWeaponConfig();
        public MeleeWeaponConfig mallet = new MeleeWeaponConfig();
        public BowConfig bow = new BowConfig();
        public BrickConfig brick = new BrickConfig();
        public CrateConfig crate = new CrateConfig();
        public BombConfig bomb = new BombConfig();
    }

    [Serializable]
    public class MeleeWeaponConfig
    {
        public float damage;
        public float knockbackM;
        public float cooldownSec;
        public float windupSec;      // visible preparation before the hit lands (readable, never blocks moving)
        public float rangeM;         // reach from the eyes
        public float structureDamage;
        public int price;
    }

    [Serializable]
    public class BowConfig
    {
        public float damageMin;
        public float damageMax;
        public float chargeSec;
        public float knockbackM;
        public float structureDamage;
        public int price;
        public float arrowSpeedMin;  // m/s, quick shot
        public float arrowSpeedMax;  // m/s, full charge
        public float arrowLifeSec;   // a stuck or lost arrow disappears after this long
        public float cooldownSec;    // between two shots
    }

    [Serializable]
    public class BrickConfig
    {
        public float damage;
        public float structureDamage;
        public int pricePer3;
    }

    [Serializable]
    public class CrateConfig
    {
        public float damage;
        public float structureDamage;
        public int price;
    }

    [Serializable]
    public class BombConfig
    {
        public float damage;
        public float radiusM;
        public float fuseSec;
        public float structureDamage;
        public float knockbackM;     // very strong, like the mallet
    }

    [Serializable]
    public class RareItemsConfig
    {
        public string[] pool = new string[0];
        public BowlingBallConfig bowlingBall = new BowlingBallConfig();
        public MagnetConfig magnet = new MagnetConfig();
        public SwapBallConfig swapBall = new SwapBallConfig();
    }

    [Serializable]
    public class BowlingBallConfig
    {
        public float damage;
        public float knockbackM;
        public float structureDamage;
        public float bustDeg;
        public float despawnIdleSec;
        public float rollSpeed;      // m/s when rolled from the hand
    }

    [Serializable]
    public class MagnetConfig
    {
        public float durationSec;
        public float radiusM;
        public float pullSpeed;      // m/s objects reach while pulled
    }

    [Serializable]
    public class SwapBallConfig
    {
        public float maxRangeM;
    }

    [Serializable]
    public class ShopConfig
    {
        public int planks4;
        public int arrows5;
        public int fan;
        public int stoneWall;
        public int teamDoor;
        public int slipperyFloor;
        public int trampoline;
        public int glassBell;
        public int safetyNet;
        public int platform;
        public int ramp;
        public int baseGenUpgrade;
        public int reinforcedPedestal;
    }

    [Serializable]
    public class BuildingConfig
    {
        public int maxPiecesPerTeam;
        public float maxHeightM;
        public float noBuildRadiusM;
        public float plankHeightM;
        public float stoneWallHeightM;
        public float reachM;            // how far ahead a piece can be placed
        public float stackReachM;      // a wall on top of a wall can be placed from this far
        public float stackAimFraction; // aimed above this part of a wall, the next one goes on top of it
        public float gridM;             // placement grid on the ground
        public float rotateStepDeg;     // automatic orientation and R step
        public float pieceWidthM;       // plank, wall, platform and ramp share this width
        public float plankThicknessM;
        public float stoneWallThicknessM;
        public float platformThicknessM;
        public float rampRunM;          // horizontal length of a ramp
        public float rampRiseM;         // height gained by a ramp
        public float doorThicknessM;
        public float slipperyThicknessM;
        public float trampolineHeightM;
        public float fanWidthM;
        public float fanHeightM;
        public float fanDepthM;
        public float pedestalRadiusM;   // the bust's pedestal (the map builds it with the same size)
        public float pedestalHeightM;
        public float wedgeSnapRangeM;   // a plank aimed this close to a pedestal goes against it
        public float glassBellWidthM;
        public float glassBellHeightM;
        public float safetyNetWidthM;
        public float safetyNetHeightM;
        public float safetyNetThicknessM;
        public float safetyNetOffsetM;  // from the bust's center toward the void
        public float bustPieceRangeM;   // how close to its own bust a builder must be for the bell or the net
        public float wedgeContactM;     // gap allowed between a plank and the pedestal for it to count as a wedge
        public float jointOverlapM;     // how far two pieces may sink into each other where they meet (corners)
        public float sceneryOverlapM;   // how far a piece's sides may sink into the scenery
        public float bustPieceAttachM;  // a bell or net this close to its spot belongs to that bust
    }

    /// <summary>What the defenses with an effect do (GDD section 9). Starting values, to tune in tests.</summary>
    [Serializable]
    public class DefensesConfig
    {
        public float slipperyPushSpeed;   // m/s toward the floor's facing, enemies only
        public float slipperyControl;     // share of their own movement enemies keep on it
        public float trampolineKnockbackM; // flat distance an enemy is thrown
        public float trampolineAngleDeg;
        public float fanRangeM;
        public float fanPlayerSpeed;      // m/s added to players in front
        public float fanObjectAccel;      // m/s² on free objects in front
        public float doorOpenDistanceM;   // a teammate this close opens the door (visual only)
    }

    [Serializable]
    public class StructureHpConfig
    {
        public float plank;
        public float stoneWall;
        public float teamDoor;
        public float slipperyFloor;
        public float trampoline;
        public float glassBell;
        public float safetyNet;
        public float fan;
        public float platform;
        public float ramp;
    }

    /// <summary>Skill rules shared by every weapon (GDD section 4). No randomness anywhere.</summary>
    [Serializable]
    public class CombatConfig
    {
        public float headshotMultiplier;  // damage factor on the head sphere (melee and arrows)
        public float momentumMaxBonus;    // extra melee knockback at full momentum (0.5 = +50 %)
        public float momentumFullSpeed;   // attacker speed (m/s) that gives the full bonus
        public float ragdollMinHitSpeed;  // a thrown object at least this fast (m/s) knocks a body into ragdoll
        public float handRadiusM;         // thickness of the punch (forgiving, never random)
        public float handObjectSpeedPerM; // speed given to a loose object per meter of knockback
        public float knockbackAngleDeg;   // take-off angle of a knocked player (the distance is the weapon's knockbackM)
        public float knockbackControl;   // 0..1: how much a knocked player steers, compared with a normal jump
        public float attackBufferSec;    // a click that early before the weapon is ready still counts
        public float headHeightM;         // top part of the body that counts as the head (x headshotMultiplier)
        public float itemHitMinSpeed;     // a thrown object at least this fast (m/s) hurts a player
        public float itemKnockbackM;      // knockback of a thrown crate or brick (GDD: medium)
    }

    /// <summary>Game feel, applied locally on each client (never pauses the host simulation).</summary>
    [Serializable]
    public class FeelConfig
    {
        public float hitStopHeavySec;      // short freeze on heavy hits
        public float screenShakeHeavy;     // 0..1 shake strength, scaled by the player's setting
        public float soundPitchVariation;  // random +/- pitch so repeated sounds never feel identical
        public float headBob;              // 0..1 camera bob while walking (player setting can lower it)
        public float weaponBob;            // 0..1 weapon bob and mouse sway in first person
        public float strafeTiltDeg;        // camera roll when moving sideways
        public float sprintFovKickDeg;     // extra field of view while sprinting
        public float landingDipMaxM;       // camera dip on hard landings
        public float stepSmoothing;        // how fast the camera glides over steps (1/s)
        public float correctionSmoothing;  // how fast the camera glides over a correction from the host (1/s)
        public float correctionMaxM;       // a longer one is a teleport: the camera is there at once
        public float launchFovKickDeg;     // extra field of view during a launch pad flight
    }

    [Serializable]
    public class MovementConfig
    {
        public float walkSpeed;
        public float sprintSpeed;
        public float jumpHeightM;
        public float gravity;        // m/s², higher than Earth so jumps never feel floaty
        public float fallMultiplier; // extra gravity while falling: quick, crisp landings
        public float stepHeightM;
        public float accelTimeSec;   // time to reach full speed on the ground
        public float stopTimeSec;    // time to stop after releasing the keys
        public float airControl;     // 0..1, share of ground control kept in the air
        public float coyoteTimeSec;  // jump still allowed this long after leaving a ledge
        public float jumpBufferSec;  // jump pressed this long before landing still counts
        public float accelSmoothness;  // 0 = linear speed changes, 1 = quick start easing into top speed
        public bool slideEnabled;      // idea still to validate (BRAINSTORM)
        public float slideSpeedBoost;  // slide (crouch while sprinting): speed factor at the start
        public float slideDurationSec;
        public float slideFriction;    // m/s lost per second while sliding
        public float slideSteer;       // m/s² of steering while sliding
        public float slideStartMinSpeed; // m/s needed to start a slide
        public float slideEndSpeed;    // the slide ends below this speed
        public float crouchSpeed;        // crouched players never walk off a ledge
        public float crouchHeightFactor; // hitbox height while crouched, relative to standing
    }
}
