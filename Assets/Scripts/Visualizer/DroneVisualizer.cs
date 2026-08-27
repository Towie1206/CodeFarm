// ═══════════════════════════════════════════════════════════════
// DroneVisualizer.cs  –  Tạo hình 3D "drone" bằng cách ghép Unity
// primitives (giống cách PlantVisualizer làm cho cây trồng).
// ═══════════════════════════════════════════════════════════════
// Cấu trúc: Thân (cầu dẹt, vàng) + 4 cánh tay/rotor (kiểu quadcopter,
// tối màu) + Mũi chỉ hướng (đỏ, tự xoay theo hướng di chuyển thật).
//
// CHỈNH SIZE/MÀU: xem các hằng số ở đầu mỗi hàm Build().
// ═══════════════════════════════════════════════════════════════
using UnityEngine;

public static class DroneVisualizer
{

    /// <summary>Gọi 1 lần từ Drone.Initialize(). Trả về Transform của
    /// "RotorGroup" để Drone.cs tự quay liên tục (hiệu ứng lơ lửng).</summary>
    public static Transform Build(Transform droneRoot)
    {
        // Ẩn renderer có sẵn trên chính GameObject Drone (nếu Editor đã
        // gắn sẵn 1 Sphere mesh) để tránh chồng hình với phần mới tạo.
        var existingRenderer = droneRoot.GetComponent<Renderer>();
        if (existingRenderer != null) existingRenderer.enabled = false;

        // ── Thân chính: cầu dẹt nhẹ, giữ màu vàng quen thuộc ─────────
        var body = Primitive(PrimitiveType.Sphere, droneRoot,
            Vector3.zero, new Vector3(0.68f, 0.44f, 0.68f),
            new Color(0.95f, 0.80f, 0.15f));
        body.name = "DroneBody";

        // ── 4 cánh tay + rotor kiểu quadcopter, đặt chéo góc ─────────
        Color armColor = new Color(0.15f, 0.15f, 0.18f);
        Color rotorColor = new Color(0.30f, 0.30f, 0.35f);

        var rotorGroup = new GameObject("RotorGroup");
        rotorGroup.transform.SetParent(droneRoot, false);

        Vector3[] armDirs =
        {
            new Vector3( 1f, 0.15f,  1f),
            new Vector3( 1f, 0.15f, -1f),
            new Vector3(-1f, 0.15f,  1f),
            new Vector3(-1f, 0.15f, -1f),
        };

        foreach (var dir in armDirs)
        {
            var n = dir.normalized;
            var armEndPos = n * 0.60f;

            // Cánh tay: cylinder mỏng nối từ thân ra đầu rotor
            var arm = Primitive(PrimitiveType.Cylinder, rotorGroup.transform,
                armEndPos * 0.5f, new Vector3(0.044f, 0.32f, 0.044f), armColor);
            arm.transform.rotation = Quaternion.FromToRotation(Vector3.up, n);

            // Rotor hub: viên nhỏ ở đầu mỗi cánh tay
            Primitive(PrimitiveType.Sphere, rotorGroup.transform,
                armEndPos, new Vector3(0.18f, 0.10f, 0.18f), rotorColor);
        }

        // ── Mũi chỉ hướng: màu đỏ, đặt phía +Z (hướng North mặc định) ──
        // Drone.cs sẽ tự xoay CẢ droneRoot theo hướng di chuyển, nên chỉ
        // cần đặt mũi cố định ở +Z cục bộ là đủ, không cần logic riêng.
        var nose = Primitive(PrimitiveType.Cylinder, droneRoot,
            new Vector3(0, 0, 0.20f), new Vector3(0.10f, 0.09f, 0.10f),
            new Color(0.90f, 0.20f, 0.20f));
        nose.transform.rotation = Quaternion.Euler(90f, 0, 0);
        nose.name = "DroneNose";

        return rotorGroup.transform;
    }

    private static GameObject Primitive(PrimitiveType type, Transform parent,
        Vector3 localPos, Vector3 localScale, Color color)
    {
        var go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;

        var r = go.GetComponent<Renderer>();

        if (r != null)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = color;
            r.material = mat;
        }

        var col = go.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying) Object.Destroy(col);
            else Object.DestroyImmediate(col);
        }

        return go;
    }
}
