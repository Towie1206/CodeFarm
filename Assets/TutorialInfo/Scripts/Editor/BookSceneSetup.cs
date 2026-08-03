using System;
using System.Linq;
using ChristinaCreatesGames.Typography.Book;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class CodeFarmBookSceneSetup
{
    private const string ScenePath = "Assets/Scenes/Book.unity";
    private const string FontPath = "Assets/Font/JetBrainsMono-Bold SDF.asset";

    private static readonly Color Ink = new(0.20f, 0.13f, 0.09f, 1f);
    private static readonly Color Cream = new(1f, 0.94f, 0.76f, 1f);
    private static readonly Color ButtonBrown = new(0.25f, 0.13f, 0.07f, 0.92f);

    [MenuItem("Tools/CodeFarm/Setup Book Scene")]
    public static void Run()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Canvas canvas = FindOrCreateCanvas();
        ClearCanvas(canvas.transform);

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
            throw new InvalidOperationException($"Khong tim thay TMP font tai {FontPath}");

        RectTransform bookRoot = CreateRect("BookUI", canvas.transform);
        Stretch(bookRoot);
        BookContents book = bookRoot.gameObject.AddComponent<BookContents>();

        TextMeshProUGUI leftText = CreatePageText(
            "LeftPageText", bookRoot, font,
            new Vector2(0.288f, 0.205f), new Vector2(0.495f, 0.805f));
        TextMeshProUGUI rightText = CreatePageText(
            "RightPageText", bookRoot, font,
            new Vector2(0.512f, 0.205f), new Vector2(0.722f, 0.805f));

        TextMeshProUGUI leftPagination = CreatePagination(
            "LeftPagination", bookRoot, font, new Vector2(0.405f, 0.145f));
        TextMeshProUGUI rightPagination = CreatePagination(
            "RightPagination", bookRoot, font, new Vector2(0.608f, 0.145f));

        Button previousButton = CreateButton(
            "PreviousButton", bookRoot, font, "◀  TRANG TRƯỚC",
            new Vector2(0.335f, 0.095f), new Vector2(230f, 48f));
        Button nextButton = CreateButton(
            "NextButton", bookRoot, font, "TRANG SAU  ▶",
            new Vector2(0.680f, 0.095f), new Vector2(230f, 48f));
        UnityEventTools.AddPersistentListener(previousButton.onClick, book.PreviousPage);
        UnityEventTools.AddPersistentListener(nextButton.onClick, book.NextPage);

        SerializedObject serializedBook = new(book);
        serializedBook.FindProperty("content").stringValue = DefaultBookContent;
        serializedBook.FindProperty("leftSide").objectReferenceValue = leftText;
        serializedBook.FindProperty("rightSide").objectReferenceValue = rightText;
        serializedBook.FindProperty("leftPagination").objectReferenceValue = leftPagination;
        serializedBook.FindProperty("rightPagination").objectReferenceValue = rightPagination;
        serializedBook.ApplyModifiedPropertiesWithoutUndo();

        leftText.text = DefaultBookContent;
        rightText.text = DefaultBookContent;
        leftText.pageToDisplay = 1;
        rightText.pageToDisplay = 2;
        leftPagination.text = "1";
        rightPagination.text = "2";
        leftText.ForceMeshUpdate();
        rightText.ForceMeshUpdate();

        EnsureEventSystem();
        EnsureSceneInBuildSettings();

        EditorUtility.SetDirty(book);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        VerifySetup(book, leftText, rightText, previousButton, nextButton);
        Debug.Log("[BookSceneSetup] PASS - Book scene da duoc setup va luu thanh cong.");
    }

    public static void RemoveBackButtonAndSave()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject backButton = GameObject.Find("BackButton");
        if (backButton != null)
            UnityEngine.Object.DestroyImmediate(backButton);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BookSceneSetup] Removed custom BackButton and kept original BookContents logic.");
    }

    public static void ApplyTutorialPagePairAndSave()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        TMP_Text rightPage = GameObject.Find("RightPageText")?.GetComponent<TMP_Text>();
        TMP_Text rightPageNumber = GameObject.Find("RightPagination")?.GetComponent<TMP_Text>();
        if (rightPage == null || rightPageNumber == null)
            throw new InvalidOperationException("Khong tim thay right page hoac pagination.");

        rightPage.pageToDisplay = 2;
        rightPageNumber.text = "2";
        EditorUtility.SetDirty(rightPage);
        EditorUtility.SetDirty(rightPageNumber);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BookSceneSetup] PASS - left page 1, right page 2 as in the tutorial.");
    }

    private static Canvas FindOrCreateCanvas()
    {
        Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObject = new("Canvas", typeof(RectTransform));
            canvas = canvasObject.AddComponent<Canvas>();
        }

        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
        canvas.planeDistance = 100f;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>() ?? canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (canvas.GetComponent<GraphicRaycaster>() == null)
            canvas.gameObject.AddComponent<GraphicRaycaster>();

        return canvas;
    }

    private static void ClearCanvas(Transform canvasTransform)
    {
        for (int i = canvasTransform.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(canvasTransform.GetChild(i).gameObject);
    }

    private static TextMeshProUGUI CreatePageText(
        string name,
        Transform parent,
        TMP_FontAsset font,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        RectTransform rect = CreateRect(name, parent);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = new Vector2(12f, 8f);
        rect.offsetMax = new Vector2(-12f, -8f);

        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = 25f;
        text.color = Ink;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.overflowMode = TextOverflowModes.Page;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.richText = true;
        text.raycastTarget = false;
        text.margin = new Vector4(6f, 4f, 6f, 4f);
        text.lineSpacing = 3f;
        text.paragraphSpacing = 7f;
        return text;
    }

    private static TextMeshProUGUI CreatePagination(
        string name,
        Transform parent,
        TMP_FontAsset font,
        Vector2 anchor)
    {
        RectTransform rect = CreateRect(name, parent);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(80f, 34f);

        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = 22f;
        text.color = Ink;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(
        string name,
        Transform parent,
        TMP_FontAsset font,
        string label,
        Vector2 anchor,
        Vector2 size)
    {
        RectTransform rect = CreateRect(name, parent);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;

        Image image = rect.gameObject.AddComponent<Image>();
        image.color = ButtonBrown;

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.86f, 0.55f, 1f);
        colors.pressedColor = new Color(0.82f, 0.67f, 0.38f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.55f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        RectTransform labelRect = CreateRect("Label", rect);
        Stretch(labelRect);
        labelRect.offsetMin = new Vector2(8f, 3f);
        labelRect.offsetMax = new Vector2(-8f, -3f);

        TextMeshProUGUI buttonText = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
        buttonText.font = font;
        buttonText.fontSize = 21f;
        buttonText.color = Cream;
        buttonText.alignment = TextAlignmentOptions.Center;
        buttonText.text = label;
        buttonText.raycastTarget = false;

        return button;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject gameObject = new(name, typeof(RectTransform));
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null)
            return;

        GameObject eventSystem = new("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
    }

    private static void EnsureSceneInBuildSettings()
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        if (scenes.Any(scene => scene.path == ScenePath))
            return;

        EditorBuildSettings.scenes = scenes
            .Concat(new[] { new EditorBuildSettingsScene(ScenePath, true) })
            .ToArray();
    }

    private static void VerifySetup(
        BookContents book,
        TMP_Text leftText,
        TMP_Text rightText,
        Button previous,
        Button next)
    {
        if (book == null || leftText == null || rightText == null)
            throw new InvalidOperationException("Book UI thieu component bat buoc.");

        if (leftText.overflowMode != TextOverflowModes.Page ||
            rightText.overflowMode != TextOverflowModes.Page)
            throw new InvalidOperationException("Book text chua o che do Page overflow.");

        if (previous.onClick.GetPersistentEventCount() != 1 ||
            next.onClick.GetPersistentEventCount() != 1)
            throw new InvalidOperationException("Book buttons chua duoc noi su kien.");

        book.NextPage();
        if (leftText.pageToDisplay != 3 || rightText.pageToDisplay != 4)
            throw new InvalidOperationException("Book khong lat dung sang cap trang 3-4.");

        book.PreviousPage();
        if (leftText.pageToDisplay != 1 || rightText.pageToDisplay != 2)
            throw new InvalidOperationException("Book khong lat dung ve cap trang 1-2.");
    }

    private const string DefaultBookContent =
        "<color=#315D50><size=38><b>SỔ TAY CODEFARM</b></size></color>\n\n" +
        "Chào mừng bạn đến với CodeFarm — nơi mỗi dòng code làm khu vườn thay đổi.\n\n" +
        "<color=#9A4F36><b>MỤC TIÊU</b></color>\n" +
        "• Điều khiển drone bằng Python.\n" +
        "• Quan sát, thử nghiệm và sửa lỗi.\n" +
        "• Tự động hóa nông trại hiệu quả.\n\n" +
        "Mở sách này khi cần xem nhanh lệnh, ý tưởng thuật toán hoặc hướng phát triển tiếp theo.\n\n" +
        "<i>Dùng hai nút bên dưới để lật từng cặp trang.</i>" +
        "<page>" +
        "<color=#315D50><size=31><b>1. LỆNH CƠ BẢN</b></size></color>\n\n" +
        "<color=#9A4F36><b>Di chuyển</b></color>\n" +
        "move(North)\nmove(South)\nmove(East)\nmove(West)\n\n" +
        "<color=#9A4F36><b>Tương tác</b></color>\n" +
        "harvest()\nplant(Entities.Grass)\ntill()\nuse_item(Items.Water)\nclear()\n\n" +
        "Hãy chạy từng lệnh riêng lẻ trước. Khi drone làm đúng, ghép chúng thành một quy trình ngắn và dễ kiểm tra." +
        "<page>" +
        "<color=#315D50><size=31><b>2. VÒNG LẶP</b></size></color>\n\n" +
        "<color=#9A4F36><b>Lặp có số lần</b></color>\n" +
        "for i in range(4):\n    move(North)\n\n" +
        "<color=#9A4F36><b>Lặp liên tục</b></color>\n" +
        "while True:\n    harvest()\n    move(East)\n\n" +
        "Dùng for khi biết trước số bước. Dùng while khi hành động phụ thuộc vào trạng thái của nông trại. Luôn kiểm tra điều kiện dừng để drone không bị kẹt." +
        "<page>" +
        "<color=#315D50><size=31><b>3. HÀM & TÁI SỬ DỤNG</b></size></color>\n\n" +
        "def farm_tile():\n    if can_harvest():\n        harvest()\n    till()\n    plant(Entities.Grass)\n\n" +
        "while True:\n    farm_tile()\n    move(East)\n\n" +
        "Hàm giúp chia một bài toán lớn thành các thao tác nhỏ. Đặt tên theo mục đích, giữ mỗi hàm tập trung vào một nhiệm vụ và thử riêng trước khi gọi trong vòng lặp." +
        "<page>" +
        "<color=#315D50><size=31><b>4. QUAN SÁT NÔNG TRẠI</b></size></color>\n\n" +
        "<color=#9A4F36><b>Truy vấn hữu ích</b></color>\n" +
        "can_harvest()\nget_entity_type()\nget_pos_x()\nget_pos_y()\nnum_items(Items.Hay)\nmeasure()\n\n" +
        "Đừng đoán trạng thái ô đất. Hãy đọc dữ liệu, ra quyết định rồi hành động. Đây là nền tảng để script hoạt động ổn định trên nhiều kích thước ruộng." +
        "<page>" +
        "<color=#315D50><size=31><b>5. RESEARCH</b></size></color>\n\n" +
        "Research mở khóa cây trồng và lệnh mới. Ưu tiên nâng cấp phục vụ trực tiếp mục tiêu hiện tại.\n\n" +
        "<color=#9A4F36><b>Quy trình gợi ý</b></color>\n" +
        "1. Đọc mục tiêu.\n2. Xem tài nguyên đang có.\n3. Mở khóa đúng công nghệ.\n4. Viết bản thử ngắn.\n5. Tối ưu sau khi chạy đúng.\n\n" +
        "Trong Sandbox, bạn có thể thử mọi ý tưởng mà không cần đi lại toàn bộ chiến dịch." +
        "<page>" +
        "<color=#315D50><size=31><b>6. CHECKLIST DEMO</b></size></color>\n\n" +
        "□ UI không che code và mục tiêu.\n" +
        "□ Research mở, cuộn và đóng được.\n" +
        "□ Drone thể hiện rõ kết quả của code.\n" +
        "□ Một màn chơi có mở đầu, thử nghiệm và hoàn thành.\n" +
        "□ Sandbox truy cập nhanh từ Level Select.\n\n" +
        "<color=#9A4F36><b>Mẹo quay trailer:</b></color> ưu tiên các cảnh trước–sau rõ ràng, thao tác chuột ngắn và một khoảnh khắc nông trại tự động chạy trơn tru.";
}
