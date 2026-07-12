// ═══════════════════════════════════════════════════════════════
// PlantVisualizer.cs  –  Tạo hình 3D đơn giản cho từng loại cây bằng
// cách ghép Unity primitives (cylinder/sphere) - KHÔNG cần asset ngoài.
// ═══════════════════════════════════════════════════════════════
// v4 - FIX: v3 vẫn quá nhỏ khi nhìn từ camera thực tế (farm rộng, nhiều
// ô hiện cùng lúc trên màn hình -> mỗi ô chiếm ít pixel hơn tưởng tượng).
// Tăng mạnh BỀ NGANG (width) - cho phép tràn nhẹ ra viền ô liền kề, giống
// cây/bụi thật ngoài đời không bao giờ gọn trong 1 khung vuông. CHIỀU CAO
// giữ nguyên như v3 (đã tính kỹ để không chọc qua Drone ở y=0.5).
//
// CHỈNH SIZE Ở ĐÂY (2 hằng số dưới) - an toàn, không bao giờ méo hình
// hay lụn xuống đất dù chỉnh số nào:
//   WIDTH_SCALE  = độ rộng/dày (quan trọng nhất vì camera game là
//                  top-down/isometric - đây là thứ người chơi thấy rõ nhất)
//   HEIGHT_SCALE = độ cao (CẨN THẬN: quá to sẽ chọc qua Drone ở y=0.5f)
// ═══════════════════════════════════════════════════════════════
using UnityEngine;

public static class PlantVisualizer
{
    // ── Chỉnh 2 số này để đổi size TẤT CẢ cây cùng lúc ──────────────
    private const float WIDTH_SCALE = 2.0f;
    private const float HEIGHT_SCALE = 2.0f;

    // Khoảng đệm nhỏ trên mặt tile - tránh z-fighting (2 mặt phẳng
    // trùng nhau gây nhấp nháy hình ảnh), không phải chỗ chỉnh size.
    private const float GROUND_OFFSET = 0.02f;

    // ── Tạo hình khi cây được trồng ────────────────────────────────
    public static GameObject CreateVisual(EntityType type, Transform parent)
    {
        var root = new GameObject("PlantVisual_" + type);
        root.transform.SetParent(parent, false);

        switch (type)
        {
            case EntityType.Grass: BuildGrass(root); break;
            case EntityType.Bush: BuildBush(root); break;
            case EntityType.Tree: BuildTree(root); break;
            case EntityType.Carrot: BuildCarrot(root); break;
            case EntityType.Sunflower: BuildSunflower(root); break;
            case EntityType.Pumpkin: BuildPumpkin(root); break;
            case EntityType.Cactus: BuildCactus(root); break;
        }
        return root;
    }

    // ── Cập nhật theo trạng thái - gọi mỗi frame từ GridManager.Update() ──
    public static void UpdateVisual(GameObject visual, PlantBase plant)
    {
        if (visual == null || plant == null) return;

        // Scale chung theo % lớn (0 -> 1) - cây "lớn dần" nhìn thấy được.
        float growScale = Mathf.Lerp(0.5f, 1f, plant.GrowProgress);
        visual.transform.localScale = Vector3.one * growScale;

        switch (plant)
        {
            case SunflowerPlant sf:
                {
                    var head = visual.transform.Find("SunflowerHead");
                    if (head != null)
                    {
                        float petalScale = Mathf.Lerp(0.6f, 1.3f, sf.Petals / 15f);
                        float topOfStem = GROUND_OFFSET + SunflowerStemHeight * HEIGHT_SCALE;
                        ApplySphereTransform(head,
                            SunflowerHeadWidth * WIDTH_SCALE * petalScale,
                            SunflowerHeadHeight * HEIGHT_SCALE * petalScale,
                            topOfStem);
                    }
                    break;
                }
            case CactusPlant cc:
                {
                    var body = visual.transform.Find("CactusBody");
                    if (body != null)
                    {
                        float sizeScale = Mathf.Lerp(0.6f, 1.4f, cc.Size / 9f);
                        ApplyCylinderTransform(body,
                            CactusDiameter * WIDTH_SCALE * sizeScale,
                            CactusHeight * HEIGHT_SCALE * sizeScale,
                            GROUND_OFFSET);
                    }
                    break;
                }
            case PumpkinPlant pp:
                {
                    var body = visual.transform.Find("PumpkinBody");
                    if (body != null && pp.IsDead)
                    {
                        var r = body.GetComponent<Renderer>();
                        if (r != null) r.material.color = new Color(0.32f, 0.18f, 0.10f);  // nâu đen khi chết
                    }
                    break;
                }
        }
    }

    // ─────────────────────────────────────────────────────────────
    #region Build shapes - từng loại cây
    // Mỗi hàm dùng CylinderAt()/SphereAt() - tự tính vị trí Y để ĐÁY
    // hình luôn chạm đúng mặt đất. BỀ NGANG (width) giờ cố tình lớn hơn
    // 1 ô (tile ~0.92 đơn vị) để nhìn rõ từ xa - cây/bụi tràn nhẹ qua ô
    // bên cạnh là bình thường, giống farm thật. CHIỀU CAO giữ nguyên mức
    // đã tính an toàn (không chọc qua Drone ở y=0.5).

    private static void BuildGrass(GameObject root)
    {
        float diameter = 0.11f * WIDTH_SCALE;
        float height = 0.20f * HEIGHT_SCALE;

        // 35 bụi cỏ rải quanh gần hết ô đất
        int count = 35;
        for (int i = 0; i < count; i++)
        {
            float angle = i * (360f / count) + Random.Range(-15f, 15f);
            var blade = CylinderAt(root.transform, diameter, height, GROUND_OFFSET,
                new Color(0.35f, 0.72f, 0.28f));
            blade.transform.localPosition += new Vector3(
                Random.Range(-4f, 3f), 0, Random.Range(-4f, 3.5f));
            blade.transform.localRotation = Quaternion.Euler(
                Random.Range(-8f, 8f), angle, Random.Range(-8f, 8f));
        }
    }

    private static void BuildBush(GameObject root)
    {
        float width = 0.62f * WIDTH_SCALE;
        float height = 0.34f * HEIGHT_SCALE;
        SphereAt(root.transform, width, height, GROUND_OFFSET,
            new Color(0.22f, 0.52f, 0.18f));
    }

    private static void BuildTree(GameObject root)
    {
        float trunkD = 0.35f * WIDTH_SCALE;
        float trunkH = 0.25f * HEIGHT_SCALE;
        CylinderAt(root.transform, trunkD, trunkH, GROUND_OFFSET,
            new Color(0.42f, 0.27f, 0.12f));

        float topOfTrunk = GROUND_OFFSET + trunkH;
        // Bề ngang tán lá TRÀN QUA viền ô liền kề (0.85 > 0.92 tile) - cố
        // ý, tán cây thật không bao giờ gọn trong 1 khung vuông. Chiều
        // cao (0.24) giữ nguyên như bản đã tính an toàn dưới Drone.
        float foliageW = 1.5f * WIDTH_SCALE;
        float foliageH = 0.32f * HEIGHT_SCALE;
        SphereAt(root.transform, foliageW, foliageH, topOfTrunk,
            new Color(0.14f, 0.42f, 0.15f));
    }

    private static void BuildCarrot(GameObject root)
    {
        // 3 củ cà rốt rải quanh tâm ô, mỗi củ có lá riêng
        Vector2[] offsets =
        {
            new Vector2(0f, 0f),
            new Vector2(1.8f, 0f),
            new Vector2(-1.8f, 0f),
            new Vector2(0f, 2.6f),
            new Vector2(1.8f, 2.6f),
            new Vector2(-1.8f, 2.6f),
            new Vector2(0f, -2.6f),
            new Vector2(1.8f, -2.6f),
            new Vector2(-1.8f, -2.6f),
        };

        float bodyD = 0.52f * WIDTH_SCALE;
        float bodyH = 0.26f * HEIGHT_SCALE;

        foreach (var off in offsets)
        {
            var carrotRoot = new GameObject("CarrotUnit");
            carrotRoot.transform.SetParent(root.transform, false);
            carrotRoot.transform.localPosition = new Vector3(off.x, 0, off.y);

            CylinderAt(carrotRoot.transform, bodyD, bodyH, GROUND_OFFSET,
                new Color(1f, 0.50f, 0f));

            float topOfBody = GROUND_OFFSET + bodyH;
            for (int i = 0; i < 3; i++)
            {
                var leaf = CylinderAt(carrotRoot.transform,
                    0.1f * WIDTH_SCALE, 0.15f * HEIGHT_SCALE, topOfBody,
                    new Color(0.20f, 0.60f, 0.20f));
                leaf.transform.localPosition += new Vector3(
                    Random.Range(-0.06f, 0.06f), 0, Random.Range(-0.06f, 0.06f));
            }
        }
    }

    // Các số của Sunflower cần dùng lại trong UpdateVisual() (khi Petals
    // đổi) nên tách thành hằng số riêng thay vì viết trực tiếp trong hàm.
    private const float SunflowerStemHeight = 0.24f;
    private const float SunflowerHeadWidth = 0.96f;
    private const float SunflowerHeadHeight = 0.14f;

    private static void BuildSunflower(GameObject root)
    {
        float stemD = 0.06f * WIDTH_SCALE;
        float stemH = SunflowerStemHeight * HEIGHT_SCALE;
        CylinderAt(root.transform, stemD, stemH, GROUND_OFFSET,
            new Color(0.20f, 0.50f, 0.16f));

        float topOfStem = GROUND_OFFSET + stemH;
        var head = SphereAt(root.transform,
            SunflowerHeadWidth * WIDTH_SCALE, SunflowerHeadHeight * HEIGHT_SCALE,
            topOfStem, new Color(1f, 0.86f, 0.10f));
        head.name = "SunflowerHead";   // UpdateVisual() tìm theo tên này
    }

    // Tương tự Cactus - tách hằng số để UpdateVisual() dùng lại đúng công thức.
    private const float CactusDiameter = 0.96f;
    private const float CactusHeight = 0.50f;

    private static void BuildCactus(GameObject root)
    {
        var body = CylinderAt(root.transform,
            CactusDiameter * WIDTH_SCALE, CactusHeight * HEIGHT_SCALE,
            GROUND_OFFSET, new Color(0.14f, 0.55f, 0.36f));
        body.name = "CactusBody";      // UpdateVisual() tìm theo tên này
    }

    private static void BuildPumpkin(GameObject root)
    {
        float width = 3.28f * WIDTH_SCALE;
        float height = 0.37f * HEIGHT_SCALE;
        var body = SphereAt(root.transform, width, height, GROUND_OFFSET,
            new Color(0.95f, 0.50f, 0.05f));
        float foliageW = .5f * WIDTH_SCALE;
        float foliageH = 0.09f * HEIGHT_SCALE;
        SphereAt(root.transform, foliageW, foliageH, GROUND_OFFSET + .7f,
            new Color(0.14f, 0.42f, 0.15f));
        body.name = "PumpkinBody";      // UpdateVisual() tìm theo tên này
    }

    #endregion

    // ─────────────────────────────────────────────────────────────
    #region Helper - tính hình học ĐÚNG, tự neo đáy vào mặt đất

    // Unity Cylinder mặc định: cao 2 đơn vị, đường kính 1 đơn vị, tâm ở
    // GIỮA (không phải ở đáy). Vì vậy: scale Y = height/2 (nửa chiều cao
    // thật), và vị trí tâm phải = baseY + scaleY để ĐÁY hình chạm đúng baseY.
    private static void ApplyCylinderTransform(Transform t, float diameter, float height, float baseY)
    {
        float sy = height / 2f;
        t.localScale = new Vector3(diameter, sy, diameter);
        t.localPosition = new Vector3(0, baseY + sy, 0);
    }

    // Unity Sphere mặc định: đường kính 1 đơn vị theo mọi trục, tâm ở
    // GIỮA. heightDiameter có thể khác widthDiameter để làm dẹt (đầu hoa,
    // bí ngô). Vị trí tâm = baseY + heightDiameter/2 để ĐÁY chạm baseY.
    private static void ApplySphereTransform(Transform t, float widthDiameter, float heightDiameter, float baseY)
    {
        t.localScale = new Vector3(widthDiameter, heightDiameter, widthDiameter);
        t.localPosition = new Vector3(0, baseY + heightDiameter / 2f, 0);
    }

    private static GameObject CylinderAt(Transform parent, float diameter, float height, float baseY, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.transform.SetParent(parent, false);
        ApplyCylinderTransform(go.transform, diameter, height, baseY);
        Finalize(go, color);
        return go;
    }

    private static GameObject SphereAt(Transform parent, float widthDiameter, float heightDiameter, float baseY, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.transform.SetParent(parent, false);
        ApplySphereTransform(go.transform, widthDiameter, heightDiameter, baseY);
        Finalize(go, color);
        return go;
    }

    private static void Finalize(GameObject go, Color color)
    {
        var renderer = go.GetComponent<Renderer>();

        if (renderer != null)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = color;
            renderer.material = mat;
        }

        var col = go.GetComponent<Collider>();
        if (col != null)
            Object.Destroy(col);
    }

    #endregion
}