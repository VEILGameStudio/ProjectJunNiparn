// CabinetInteriorPrefabBuilder
// Editor-only tool: builds the CabinetInteriorPuzzle prefab (a picture of the cabinet's inside
// with a clickable cookie box that opens the cookie box close-up).
// Run it from: Tools > JunNiparn > Create Cabinet Interior Prefab.
// It writes: Assets/_Project/Prefabs/Puzzles/CabinetInteriorPuzzle.prefab
//
//   CabinetInteriorPuzzle   layer Interactable, click box, CabinetInteriorView
//     CookieBox             CookieBoxInteractable (+ its CloseUp canvas, built by CookieBoxPrefabBuilder)
//     InteriorCanvas        Screen Space Overlay, 1920 x 1080, Match 0.5, sort order -20
//       InteriorPanel       switched off; dark background + the cabinet inside picture
//         CookieBoxButton   Button with a Highlighted colour
//         CloseButton
// Put this on: nothing. It is an Editor script.

using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class CabinetInteriorPrefabBuilder
{
    private const string PrefabPath = CookieBoxPrefabBuilder.PrefabFolder + "/CabinetInteriorPuzzle.prefab";

    // Builds the prefab and selects it in the Project window.
    [MenuItem("Tools/JunNiparn/Create Cabinet Interior Prefab")]
    public static void CreatePrefab()
    {
        string art = CookieBoxPrefabBuilder.ArtFolder;
        Sprite tapedBox = CookieBoxPrefabBuilder.LoadSprite("Tape-on cookie.png");
        Sprite cutBox = CookieBoxPrefabBuilder.LoadSprite("cookie.png");
        Sprite openedBox = CookieBoxPrefabBuilder.LoadSprite("Incookie.png");
        Sprite lidSprite = CookieBoxPrefabBuilder.LoadSprite("Cookie jar lid.png");
        Sprite tapeScrapSprite = CookieBoxPrefabBuilder.LoadSprite("tape1.png");
        Sprite cutterSprite = CookieBoxPrefabBuilder.LoadSprite("Cutter.png");
        ItemData cutterItem = AssetDatabase.LoadAssetAtPath<ItemData>(CookieBoxPrefabBuilder.CutterItemPath);

        if (tapedBox == null || cutBox == null || openedBox == null || lidSprite == null || tapeScrapSprite == null || cutterSprite == null || cutterItem == null)
        {
            EditorUtility.DisplayDialog("Cabinet Interior", "Some cookie box art or Cutter_Item is missing in " + art + ". See the Console for which one.", "OK");
            return;
        }
        if (!AssetDatabase.IsValidFolder(CookieBoxPrefabBuilder.PrefabFolder))
        {
            Debug.LogError("CabinetInteriorPrefabBuilder: the folder " + CookieBoxPrefabBuilder.PrefabFolder + " does not exist. Create it in the Project window and run the tool again.");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
        {
            bool replace = EditorUtility.DisplayDialog("Cabinet Interior", PrefabPath + " already exists. Replace it?", "Replace", "Cancel");
            if (!replace)
            {
                return;
            }
        }

        int interactableLayer = LayerMask.NameToLayer(GameLayers.Interactable);
        int uiLayer = LayerMask.NameToLayer("UI");

        GameObject root = new GameObject("CabinetInteriorPuzzle");
        root.layer = interactableLayer;
        BoxCollider clickBox = root.AddComponent<BoxCollider>();
        clickBox.isTrigger = true;
        clickBox.size = new Vector3(1.6f, 2.4f, 0.8f);
        clickBox.center = new Vector3(0f, 1.2f, 0f);

        // The cookie box puzzle lives under the root. Its own click box is not used in the room.
        GameObject cookieBoxObject = new GameObject("CookieBox");
        cookieBoxObject.layer = interactableLayer;
        cookieBoxObject.transform.SetParent(root.transform, false);
        BoxCollider cookieClickBox = cookieBoxObject.AddComponent<BoxCollider>();
        cookieClickBox.isTrigger = true;
        cookieClickBox.size = new Vector3(0.1f, 0.1f, 0.1f);
        cookieClickBox.enabled = false; // never clicked from the room; the picture's button opens it
        CookieBoxCloseUp closeUp = CookieBoxPrefabBuilder.BuildCloseUp(cookieBoxObject.transform, tapedBox, cutBox, openedBox, lidSprite, tapeScrapSprite, cutterSprite, cutterItem);
        CookieBoxInteractable cookieInteractable = cookieBoxObject.AddComponent<CookieBoxInteractable>();
        SerializedObject cookieSerialized = new SerializedObject(cookieInteractable);
        cookieSerialized.FindProperty("uniqueId").stringValue = "prayer_room_cookie_box";
        cookieSerialized.FindProperty("closeUp").objectReferenceValue = closeUp;
        cookieSerialized.FindProperty("openedSprite").objectReferenceValue = openedBox;
        cookieSerialized.ApplyModifiedPropertiesWithoutUndo();

        // The picture of the inside.
        GameObject canvasObject = new GameObject("InteriorCanvas", typeof(RectTransform));
        canvasObject.layer = uiLayer;
        canvasObject.transform.SetParent(root.transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -20; // under the cookie box close-up (-10) and UIRoot (0), so the inventory button stays visible
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject panel = CookieBoxPrefabBuilder.MakeUiObject("InteriorPanel", canvasObject.transform, uiLayer);
        CookieBoxPrefabBuilder.StretchToParent(panel.GetComponent<RectTransform>());
        Image background = panel.AddComponent<Image>();
        background.color = new Color(0.12f, 0.08f, 0.05f, 0.95f);

        // Placeholder for the cabinet inside picture: Intern B puts the real art in the Image 'CabinetInside'.
        GameObject inside = CookieBoxPrefabBuilder.MakeImage("CabinetInside", panel.transform, uiLayer, null, Vector2.zero, new Vector2(1200f, 880f));
        inside.GetComponent<Image>().color = new Color(0.35f, 0.24f, 0.15f, 1f);

        GameObject buttonObject = CookieBoxPrefabBuilder.MakeImage("CookieBoxButton", panel.transform, uiLayer, tapedBox, new Vector2(0f, -120f), new Vector2(360f, 360f));
        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.raycastTarget = true;
        Button cookieButton = buttonObject.AddComponent<Button>();
        cookieButton.targetGraphic = buttonImage;
        ColorBlock colors = cookieButton.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 0.6f, 1f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.6f, 1f);
        colors.selectedColor = colors.highlightedColor;
        cookieButton.colors = colors;

        Button closeButton = CookieBoxPrefabBuilder.MakeCloseButton(panel.transform, uiLayer);
        panel.SetActive(false);

        CabinetInteriorView view = root.AddComponent<CabinetInteriorView>();
        SerializedObject serialized = new SerializedObject(view);
        serialized.FindProperty("uniqueId").stringValue = "prayer_room_cabinet_interior";
        serialized.FindProperty("interiorPanel").objectReferenceValue = panel;
        serialized.FindProperty("cookieBoxButton").objectReferenceValue = cookieButton;
        serialized.FindProperty("cookieBox").objectReferenceValue = cookieInteractable;
        serialized.FindProperty("closeButton").objectReferenceValue = closeButton;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);

        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("CabinetInteriorPrefabBuilder: made " + PrefabPath + ". Put it on the cabinet in Zone_PrayerRoom and give each copy its own Unique Ids.");
    }
}
