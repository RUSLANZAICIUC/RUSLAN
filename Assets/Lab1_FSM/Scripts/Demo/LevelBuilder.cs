using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Lab1.FSM
{
    /// <summary>
    /// Процедурный генератор арены "Cyber-Tactical Arena":
    /// сетчатый пол, стены со светящейся неоновой кромкой, NavMesh,
    /// составной игрок-оперативник, голографические маяки патруля,
    /// Sentinel Enforcer (тип 1) и Phase Stalker (тип 2).
    /// </summary>
    public class LevelBuilder : MonoBehaviour
    {
        [Header("Игрок (Оперативник)")]
        public Vector3 playerSpawn = new Vector3(0f, 0f, -6.5f);
        public float playerSpeed = 5.4f;

        [Header("Обычный враг — Sentinel (тип 1)")]
        public Vector3 normalSpawn = new Vector3(-11.5f, 0f, 6.5f);
        public float normalViewRadius = 8f;
        public float normalViewAngle = 180f;
        public float normalPatrolSpeed = 2.3f;
        public float normalChaseSpeed = 3.8f;
        public int normalDamage = 10;

        [Header("Телепортирующийся враг — Phase Stalker (тип 2)")]
        public Vector3 teleporterSpawn = new Vector3(5.5f, 0f, 6.5f);
        public float scanRadius = 1.0f;
        public float scanInterval = 0.85f;
        public float teleportCooldown = 4.5f;
        public float teleportMaxDistance = 6.5f;
        public float teleporterPatrolSpeed = 1.9f;
        public float teleporterChaseSpeed = 2.5f;
        public int teleporterDamage = 15;

        // Палитра Cyber-Tactical Arena
        static readonly Color FloorBg = new Color(0.065f, 0.09f, 0.135f);
        static readonly Color FloorMajorGrid = new Color(0.11f, 0.24f, 0.34f);
        static readonly Color FloorMinorGrid = new Color(0.085f, 0.14f, 0.21f);
        static readonly Color WallBodyColor = new Color(0.12f, 0.15f, 0.21f);
        static readonly Color WallCapColor = new Color(0.20f, 0.26f, 0.35f);
        static readonly Color HubNeonColor = new Color(0.08f, 0.82f, 1.0f);
        static readonly Color LeftNeonColor = new Color(0.15f, 0.92f, 0.72f);
        static readonly Color RightNeonColor = new Color(0.75f, 0.32f, 1.0f);

        static readonly Color PlayerArmorColor = new Color(0.16f, 0.22f, 0.32f);
        static readonly Color PlayerVisorColor = new Color(0.15f, 0.85f, 1.0f);
        static readonly Color SentinelChassisColor = new Color(0.22f, 0.25f, 0.31f);
        static readonly Color StalkerChassisColor = new Color(0.14f, 0.11f, 0.22f);

        // Стены арены: (centerX, centerZ, sizeX, sizeZ, sectorTag: 0=hub, 1=left, 2=right)
        struct WallDef
        {
            public float x, z, sx, sz;
            public int sector;
            public WallDef(float x, float z, float sx, float sz, int sector)
            {
                this.x = x; this.z = z; this.sx = sx; this.sz = sz; this.sector = sector;
            }
        }

        static readonly WallDef[] Walls =
        {
            // Периметр (внутренняя область 30 x 20)
            new WallDef(0f, 10.5f, 32f, 1f, 0),
            new WallDef(0f, -10.5f, 32f, 1f, 0),
            new WallDef(-15.5f, 0f, 1f, 20f, 1),
            new WallDef(15.5f, 0f, 1f, 20f, 2),

            // Центральные перегородки (создают 3 прохода между секторами)
            new WallDef(0f, 6.2f, 1.2f, 5.2f, 0),
            new WallDef(0f, -2.0f, 1.2f, 4.4f, 0),

            // Левый сектор — Sentinel (огибаемые укрытия и колонна)
            new WallDef(-7.5f, 2.5f, 4.4f, 1.2f, 1),
            new WallDef(-10.5f, -4.5f, 1.3f, 4.2f, 1),
            new WallDef(-4.5f, -4.8f, 2.2f, 2.2f, 1),
            new WallDef(-7.5f, 7.2f, 1.6f, 1.6f, 1),

            // Правый сектор — Phase Chamber (пилоны и Г-образное укрытие)
            new WallDef(6.5f, 2.0f, 1.3f, 4.8f, 2),
            new WallDef(10.8f, 4.2f, 3.8f, 1.2f, 2),
            new WallDef(10.2f, -4.8f, 2.2f, 2.2f, 2),
            new WallDef(5.0f, -6.5f, 1.6f, 1.6f, 2),
        };

        static readonly Vector3[] NormalRoute =
        {
            new Vector3(-12.5f, 0f, 7.0f),
            new Vector3(-3.0f, 0f, 7.0f),
            new Vector3(-2.5f, 0f, -7.5f),
            new Vector3(-12.5f, 0f, -7.5f),
        };

        static readonly Vector3[] TeleportRoute =
        {
            new Vector3(4.0f, 0f, 7.2f),
            new Vector3(13.2f, 0f, 7.2f),
            new Vector3(13.2f, 0f, -7.8f),
            new Vector3(8.0f, 0f, -1.5f),
        };

        void Awake()
        {
            Build();
        }

        void Build()
        {
            SetupCamera();
            SetupLights();

            var level = new GameObject("Level");
            level.transform.SetParent(transform, false);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor_Grid";
            floor.transform.SetParent(level.transform, false);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(31f, 1f, 21f);
            floor.GetComponent<Renderer>().sharedMaterial =
                MaterialUtil.CreateGridFloorMaterial(FloorBg, FloorMajorGrid, FloorMinorGrid, 15.5f, 10.5f);

            for (int i = 0; i < Walls.Length; i++)
                BuildStyledWall(level.transform, "Wall_" + i, Walls[i]);

            var surface = level.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            var player = CreatePlayer();
            var normalPoints = CreateWaypoints("Waypoints_Sentinel", NormalRoute, LeftNeonColor);
            var teleportPoints = CreateWaypoints("Waypoints_PhaseStalker", TeleportRoute, RightNeonColor);
            CreateNormalEnemy(normalPoints, player);
            CreateTeleportEnemy(teleportPoints, player);

            var hud = new GameObject("HUD");
            hud.transform.SetParent(transform, false);
            hud.AddComponent<DemoHud>();
        }

        void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.orthographic = false;
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.045f, 0.07f);
            cam.transform.SetPositionAndRotation(new Vector3(0f, 27f, -18f), Quaternion.Euler(58f, 0f, 0f));

            var fit = cam.GetComponent<CameraFit>();
            if (fit == null) fit = cam.gameObject.AddComponent<CameraFit>();
            fit.arenaSize = new Vector2(32f, 22f);
        }

        void SetupLights()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.32f, 0.38f, 0.46f);

            if (FindAnyObjectByType<Light>() == null)
            {
                var dirGo = new GameObject("Directional Light");
                dirGo.transform.SetParent(transform, false);
                dirGo.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
                var dir = dirGo.AddComponent<Light>();
                dir.type = LightType.Directional;
                dir.color = new Color(0.92f, 0.96f, 1.0f);
                dir.intensity = 1.25f;
                dir.shadows = LightShadows.Soft;
            }

            CreateAccentLight("Light_LeftSector", new Vector3(-8f, 5f, 0f), LeftNeonColor, 14f, 2.2f);
            CreateAccentLight("Light_RightSector", new Vector3(8.5f, 5f, 0f), RightNeonColor, 14f, 2.5f);
            CreateAccentLight("Light_Hub", new Vector3(0f, 4.5f, -6f), HubNeonColor, 11f, 2.0f);
        }

        void CreateAccentLight(string name, Vector3 pos, Color color, float range, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        void BuildStyledWall(Transform parent, string name, WallDef w)
        {
            Color neon = w.sector == 1 ? LeftNeonColor : (w.sector == 2 ? RightNeonColor : HubNeonColor);

            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(w.x, 0f, w.z);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            body.transform.localScale = new Vector3(w.sx, 2.0f, w.sz);
            MaterialUtil.Paint(body, WallBodyColor, 0.35f, 0.3f);

            var cap = CreatePart(PrimitiveType.Cube, root.transform, "Cap",
                new Vector3(0f, 2.06f, 0f), new Vector3(Mathf.Max(0.2f, w.sx - 0.14f), 0.12f, Mathf.Max(0.2f, w.sz - 0.14f)),
                WallCapColor, false, 0.5f, 0.4f);
            cap.name = "Cap";

            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = "NeonTrim";
            strip.transform.SetParent(root.transform, false);
            strip.transform.localPosition = new Vector3(0f, 1.98f, 0f);
            strip.transform.localScale = new Vector3(w.sx + 0.04f, 0.055f, w.sz + 0.04f);
            DestroyImmediate(strip.GetComponent<Collider>());
            MaterialUtil.PaintEmissive(strip, neon, 1.35f);
        }

        static GameObject CreatePart(PrimitiveType type, Transform parent, string name,
            Vector3 localPos, Vector3 scale, Color color, bool keepCollider,
            float smoothness = 0.45f, float metallic = 0.2f)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (!keepCollider) DestroyImmediate(go.GetComponent<Collider>());
            MaterialUtil.Paint(go, color, smoothness, metallic);
            return go;
        }

        static GameObject CreateEmissivePart(PrimitiveType type, Transform parent, string name,
            Vector3 localPos, Vector3 scale, Color color, float intensity = 1.6f)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            DestroyImmediate(go.GetComponent<Collider>());
            MaterialUtil.PaintEmissive(go, color, intensity);
            return go;
        }

        PlayerController CreatePlayer()
        {
            var go = new GameObject("Operative_Player") { tag = "Player" };
            go.transform.position = playerSpawn;

            var cc = go.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 1f, 0f);
            cc.height = 2f;
            cc.radius = 0.4f;

            var torso = CreatePart(PrimitiveType.Capsule, go.transform, "Torso",
                new Vector3(0f, 0.92f, 0f), new Vector3(0.72f, 0.78f, 0.56f), PlayerArmorColor, false, 0.6f, 0.4f);
            var chestCore = CreatePart(PrimitiveType.Cube, go.transform, "ChestCore",
                new Vector3(0f, 1.05f, 0.22f), new Vector3(0.32f, 0.34f, 0.22f), PlayerVisorColor, false, 0.7f, 0.2f);
            var head = CreatePart(PrimitiveType.Sphere, go.transform, "Helmet",
                new Vector3(0f, 1.68f, 0f), new Vector3(0.46f, 0.46f, 0.48f), PlayerArmorColor, false, 0.7f, 0.5f);
            var visor = CreateEmissivePart(PrimitiveType.Cube, head.transform, "Visor",
                new Vector3(0f, 0.04f, 0.38f), new Vector3(0.78f, 0.26f, 0.35f), PlayerVisorColor, 2.0f);
            CreatePart(PrimitiveType.Cube, go.transform, "Shoulders",
                new Vector3(0f, 1.30f, 0f), new Vector3(0.96f, 0.22f, 0.44f), PlayerArmorColor, false, 0.55f, 0.4f);
            var pack = CreateEmissivePart(PrimitiveType.Cube, go.transform, "Thruster",
                new Vector3(0f, 1.05f, -0.32f), new Vector3(0.26f, 0.42f, 0.18f), PlayerVisorColor, 1.5f);
            CreateOrbitRing(go.transform, "GroundRing", new Vector3(0f, 0.05f, 0f), 0.56f, 0.05f, PlayerVisorColor);
            CreateEmissivePart(PrimitiveType.Cube, go.transform, "DirArrow",
                new Vector3(0f, 0.05f, 0.58f), new Vector3(0.18f, 0.03f, 0.28f), PlayerVisorColor, 1.4f);

            var pc = go.AddComponent<PlayerController>();
            pc.moveSpeed = playerSpeed;

            var health = go.AddComponent<PlayerHealth>();
            health.bodyRenderers = new[]
            {
                chestCore.GetComponent<Renderer>(),
                visor.GetComponent<Renderer>(),
                pack.GetComponent<Renderer>()
            };
            health.baseColor = PlayerVisorColor;
            health.spawnPoint = playerSpawn;
            return pc;
        }

        Transform[] CreateWaypoints(string rootName, Vector3[] positions, Color color)
        {
            var root = new GameObject(rootName).transform;
            root.SetParent(transform, false);
            var result = new Transform[positions.Length];

            for (int i = 0; i < positions.Length; i++)
            {
                var wp = new GameObject("Beacon_" + i).transform;
                wp.SetParent(root, false);
                wp.position = positions[i];

                CreateEmissivePart(PrimitiveType.Cylinder, wp, "Pad",
                    new Vector3(0f, 0.02f, 0f), new Vector3(0.65f, 0.02f, 0.65f), color * 0.55f, 1.1f);

                var crystal = CreateEmissivePart(PrimitiveType.Cube, wp, "HoloPrism",
                    new Vector3(0f, 0.48f, 0f), new Vector3(0.24f, 0.24f, 0.24f), color, 1.8f);
                crystal.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
                crystal.AddComponent<Spinner>().speed = new Vector3(0f, 95f, 0f);
                crystal.AddComponent<Bobber>().amplitude = 0.08f;

                result[i] = wp;
            }
            return result;
        }

        static void ConfigureAgent(NavMeshAgent agent, int priority)
        {
            agent.radius = 0.45f;
            agent.height = 2f;
            agent.baseOffset = 0f;
            agent.acceleration = 32f;
            agent.angularSpeed = 720f;
            agent.stoppingDistance = 0.1f;
            agent.autoBraking = true;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            agent.avoidancePriority = priority;
        }

        void CreateNormalEnemy(Transform[] points, PlayerController player)
        {
            var go = new GameObject("Enemy_Sentinel");
            go.transform.SetPositionAndRotation(normalSpawn, Quaternion.Euler(0f, 90f, 0f));

            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1f, 0f);
            col.radius = 0.45f;
            col.height = 2f;

            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);

            // Мех-страж: корпус, наплечники, голова с визором, энергоядро и боковые излучатели
            CreatePart(PrimitiveType.Cylinder, visual, "Base",
                new Vector3(0f, 0.35f, 0f), new Vector3(0.86f, 0.35f, 0.86f), SentinelChassisColor, false, 0.4f, 0.5f);
            var torso = CreatePart(PrimitiveType.Cube, visual, "Torso",
                new Vector3(0f, 1.05f, 0f), new Vector3(0.84f, 0.88f, 0.68f), SentinelChassisColor, false, 0.5f, 0.5f);
            CreatePart(PrimitiveType.Cube, visual, "Shoulders",
                new Vector3(0f, 1.35f, 0f), new Vector3(1.16f, 0.28f, 0.56f), new Color(0.16f, 0.19f, 0.25f), false, 0.55f, 0.55f);
            CreatePart(PrimitiveType.Cube, visual, "Head",
                new Vector3(0f, 1.72f, 0.04f), new Vector3(0.48f, 0.34f, 0.48f), SentinelChassisColor, false, 0.6f, 0.5f);

            var visor = CreateEmissivePart(PrimitiveType.Cube, visual, "Visor",
                new Vector3(0f, 1.72f, 0.28f), new Vector3(0.44f, 0.13f, 0.12f), LeftNeonColor, 1.8f);
            var core = CreateEmissivePart(PrimitiveType.Sphere, visual, "StateCore",
                new Vector3(0f, 1.12f, 0.34f), new Vector3(0.32f, 0.32f, 0.18f), LeftNeonColor, 1.8f);
            var backCore = CreateEmissivePart(PrimitiveType.Cube, visual, "BackCore",
                new Vector3(0f, 1.15f, -0.36f), new Vector3(0.36f, 0.44f, 0.12f), LeftNeonColor, 1.6f);

            CreatePart(PrimitiveType.Cylinder, visual, "ArmPod_L",
                new Vector3(-0.58f, 1.02f, 0.12f), new Vector3(0.22f, 0.36f, 0.22f), new Color(0.15f, 0.18f, 0.23f), false, 0.5f, 0.6f)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreatePart(PrimitiveType.Cylinder, visual, "ArmPod_R",
                new Vector3(0.58f, 1.02f, 0.12f), new Vector3(0.22f, 0.36f, 0.22f), new Color(0.15f, 0.18f, 0.23f), false, 0.5f, 0.6f)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            ConfigureAgent(go.AddComponent<NavMeshAgent>(), 40);

            var fov = go.AddComponent<FieldOfViewSensor>();
            fov.viewRadius = normalViewRadius;
            fov.viewAngle = normalViewAngle;

            var enemy = go.AddComponent<NormalEnemy>();
            enemy.displayName = "Sentinel (Обычный)";
            enemy.patrolPoints = points;
            enemy.visualRoot = visual;
            enemy.patrolSpeed = normalPatrolSpeed;
            enemy.chaseSpeed = normalChaseSpeed;
            enemy.searchSpeed = normalPatrolSpeed * 1.28f;
            enemy.attackDamage = normalDamage;
            enemy.attackRange = 1.6f;
            enemy.attackCooldown = 1.0f;
            enemy.loseTargetDelay = 0.65f;
            enemy.SetPlayer(player);

            go.AddComponent<VisionConeRenderer>();
            var view = go.AddComponent<EnemyView>();
            view.scaleTarget = torso.transform;
            view.accentRenderers = new[]
            {
                visor.GetComponent<Renderer>(),
                core.GetComponent<Renderer>(),
                backCore.GetComponent<Renderer>()
            };
        }

        void CreateTeleportEnemy(Transform[] points, PlayerController player)
        {
            var go = new GameObject("Enemy_PhaseStalker");
            go.transform.SetPositionAndRotation(teleporterSpawn, Quaternion.Euler(0f, 180f, 0f));

            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1f, 0f);
            col.radius = 0.45f;
            col.height = 2f;

            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);

            // Фазовый сталкер: парящий кристальный монолит + 2 вращающихся орбитальных кольца + ядро
            var hoverRoot = new GameObject("HoverBody").transform;
            hoverRoot.SetParent(visual, false);
            hoverRoot.gameObject.AddComponent<Bobber>().amplitude = 0.12f;

            var spire = CreatePart(PrimitiveType.Cube, hoverRoot, "Spire",
                new Vector3(0f, 1.05f, 0f), new Vector3(0.56f, 1.15f, 0.56f), StalkerChassisColor, false, 0.7f, 0.6f);
            spire.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

            var headCrystal = CreateEmissivePart(PrimitiveType.Cube, hoverRoot, "HeadPrism",
                new Vector3(0f, 1.92f, 0f), new Vector3(0.36f, 0.36f, 0.36f), RightNeonColor, 1.9f);
            headCrystal.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            headCrystal.AddComponent<Spinner>().speed = new Vector3(0f, 120f, 0f);

            var coreOrb = CreateEmissivePart(PrimitiveType.Sphere, hoverRoot, "PhaseCore",
                new Vector3(0f, 1.15f, 0.32f), new Vector3(0.28f, 0.28f, 0.28f), RightNeonColor, 2.0f);

            var ring1 = CreateOrbitRing(hoverRoot, "HaloRing_1", new Vector3(0f, 1.18f, 0f), 0.72f, 0.055f, RightNeonColor);
            ring1.transform.localRotation = Quaternion.Euler(24f, 0f, 18f);
            ring1.AddComponent<Spinner>().speed = new Vector3(0f, 150f, 0f);

            var ring2 = CreateOrbitRing(hoverRoot, "HaloRing_2", new Vector3(0f, 1.18f, 0f), 0.64f, 0.045f, HubNeonColor);
            ring2.transform.localRotation = Quaternion.Euler(-26f, 0f, -15f);
            ring2.AddComponent<Spinner>().speed = new Vector3(0f, -175f, 0f);

            CreatePart(PrimitiveType.Cube, hoverRoot, "Wing_L",
                new Vector3(-0.52f, 1.28f, -0.08f), new Vector3(0.14f, 0.78f, 0.32f), StalkerChassisColor, false, 0.65f, 0.6f)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            CreatePart(PrimitiveType.Cube, hoverRoot, "Wing_R",
                new Vector3(0.52f, 1.28f, -0.08f), new Vector3(0.14f, 0.78f, 0.32f), StalkerChassisColor, false, 0.65f, 0.6f)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -18f);

            ConfigureAgent(go.AddComponent<NavMeshAgent>(), 50);

            var scanner = go.AddComponent<RadialScanSensor>();
            scanner.scanRadius = scanRadius;
            scanner.scanInterval = scanInterval;

            var ability = go.AddComponent<TeleportAbility>();
            ability.cooldown = teleportCooldown;
            ability.maxDistance = teleportMaxDistance;

            var enemy = go.AddComponent<TeleportEnemy>();
            enemy.displayName = "Phase Stalker (Телепортер)";
            enemy.patrolPoints = points;
            enemy.visualRoot = visual;
            enemy.patrolSpeed = teleporterPatrolSpeed;
            enemy.chaseSpeed = teleporterChaseSpeed;
            enemy.searchSpeed = teleporterPatrolSpeed * 1.3f;
            enemy.attackDamage = teleporterDamage;
            enemy.attackRange = 1.3f;
            enemy.attackCooldown = 1.2f;
            enemy.loseTargetDelay = 1.0f;
            enemy.idleDuration = 1.5f;
            enemy.SetPlayer(player);

            go.AddComponent<ScanPulseRenderer>();
            var view = go.AddComponent<EnemyView>();
            view.scaleTarget = spire.transform;
            view.accentRenderers = new[]
            {
                headCrystal.GetComponent<Renderer>(),
                coreOrb.GetComponent<Renderer>()
            };
        }

        static GameObject CreateOrbitRing(Transform parent, string name, Vector3 localPos, float radius, float width, Color color, int segments = 32)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = segments;
            lr.widthMultiplier = width;
            lr.sharedMaterial = MaterialUtil.Unlit(Color.white);
            lr.startColor = color;
            lr.endColor = color;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                lr.SetPosition(i, new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius));
            }
            return go;
        }
    }
}
