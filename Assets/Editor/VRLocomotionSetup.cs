using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

/// <summary>
/// Editor utility to complete Unity Learn VR Pathway - 1.2 VR Locomotion (sections 3-6).
/// Menu: Tools/VR Course/Setup Locomotion (1.2)
/// </summary>
public static class VRLocomotionSetup
{
    private const string XriActionsPath = "Assets/Samples/XR Interaction Toolkit/3.1.3/Starter Assets/XRI Default Input Actions.inputactions";
    private const string CircularReticlePath = "Assets/_Course Library/_Prefabs/VR/Reticles/VR_Reticle_Circular.prefab";
    private const string SquareReticlePath = "Assets/_Course Library/_Prefabs/VR/Reticles/VR_Reticle_Square.prefab";
    private const string MatBlackPath = "Assets/_Course Library/_Prefabs/Rugs/Mat_Rect_Black.prefab";
    private const string MatRoundBluePath = "Assets/_Course Library/_Prefabs/Rugs/Mat_Round_Blue.prefab";

    [MenuItem("Tools/VR Course/Setup Locomotion (1.2)")]
    public static void Setup()
    {
        var locomotionGo = GameObject.Find("Locomotion");
        if (locomotionGo == null)
        {
            Debug.LogError("[VRLocomotionSetup] No se encontró el GameObject 'Locomotion' en la escena.");
            return;
        }

        var mediator = locomotionGo.GetComponent<LocomotionMediator>();
        if (mediator == null)
        {
            Debug.LogError("[VRLocomotionSetup] 'Locomotion' no tiene LocomotionMediator.");
            return;
        }

        var actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(XriActionsPath);
        if (actionsAsset == null)
        {
            Debug.LogError("[VRLocomotionSetup] No se encontró el InputActionAsset en: " + XriActionsPath);
            return;
        }

        var leftTurn = FindActionReference(actionsAsset, "XRI Left Locomotion/Turn");
        var rightTurn = FindActionReference(actionsAsset, "XRI Right Locomotion/Turn");
        var leftSnapTurn = FindActionReference(actionsAsset, "XRI Left Locomotion/Snap Turn");
        var rightSnapTurn = FindActionReference(actionsAsset, "XRI Right Locomotion/Snap Turn");

        // --- Section 2 adjustment + Section 3: Snap Turn (right only) & Continuous Turn (left only) ---
        var snapTurn = locomotionGo.GetComponentInChildren<SnapTurnProvider>(true);
        if (snapTurn != null)
        {
            var so = new SerializedObject(snapTurn);
            so.FindProperty("m_Mediator").objectReferenceValue = mediator;
            SetInputActionReference(so, "m_LeftHandTurnInput", leftSnapTurn, setNone: true);  // tutorial: left = None on Snap Turn
            SetInputActionReference(so, "m_RightHandTurnInput", rightSnapTurn, setNone: false);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(snapTurn);
            Debug.Log("[VRLocomotionSetup] Snap Turn configurado (solo mano derecha).");
        }
        else
        {
            Debug.LogWarning("[VRLocomotionSetup] No se encontró SnapTurnProvider (se esperaba de la sección 2).");
        }

        var continuousGo = FindOrCreateChild(locomotionGo.transform, "Continuous Turn");
        var continuous = continuousGo.GetComponent<ContinuousTurnProvider>();
        if (continuous == null) continuous = Undo.AddComponent<ContinuousTurnProvider>(continuousGo);
        {
            var so = new SerializedObject(continuous);
            so.FindProperty("m_Mediator").objectReferenceValue = mediator;
            so.FindProperty("m_TransformationPriority").intValue = 0;
            so.FindProperty("m_TurnSpeed").floatValue = 60f;
            so.FindProperty("m_EnableTurnLeftRight").boolValue = true;
            so.FindProperty("m_EnableTurnAround").boolValue = true;
            SetInputActionReference(so, "m_LeftHandTurnInput", leftTurn, setNone: false);   // left = Turn
            SetInputActionReference(so, "m_RightHandTurnInput", rightTurn, setNone: true);   // tutorial: right = None on Continuous Turn
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(continuous);
            Debug.Log("[VRLocomotionSetup] Continuous Turn creado/configurado (solo mano izquierda).");
        }

        // --- Section 4: Teleportation Provider + Teleportation Area on the rug/mat ---
        var teleportGo = FindOrCreateChild(locomotionGo.transform, "Teleport");
        var teleportProvider = teleportGo.GetComponent<TeleportationProvider>();
        if (teleportProvider == null) teleportProvider = Undo.AddComponent<TeleportationProvider>(teleportGo);
        {
            var so = new SerializedObject(teleportProvider);
            so.FindProperty("m_Mediator").objectReferenceValue = mediator;
            so.FindProperty("m_TransformationPriority").intValue = 0;
            so.FindProperty("m_DelayTime").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(teleportProvider);
            Debug.Log("[VRLocomotionSetup] Teleportation Provider creado/configurado.");
        }

        var reticle = AssetDatabase.LoadAssetAtPath<GameObject>(CircularReticlePath);
        if (reticle == null) reticle = AssetDatabase.LoadAssetAtPath<GameObject>(SquareReticlePath);

        // Make the existing Mat_Rect_Black (or a Rug_*) a Teleportation Area
        TeleportationArea area = null;
        var matBlack = GameObject.Find("Mat_Rect_Black");
        if (matBlack != null)
        {
            area = matBlack.GetComponent<TeleportationArea>();
            if (area == null) area = Undo.AddComponent<TeleportationArea>(matBlack);
        }
        else
        {
            // fallback: any object with "Rug" in name
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name.ToLower().Contains("rug"))
                {
                    area = t.GetComponent<TeleportationArea>();
                    if (area == null) area = Undo.AddComponent<TeleportationArea>(t.gameObject);
                    matBlack = t.gameObject;
                    break;
                }
            }
        }

        if (area != null)
        {
            var so = new SerializedObject(area);
            so.FindProperty("m_TeleportationProvider").objectReferenceValue = teleportProvider;
            if (reticle != null)
                so.FindProperty("m_CustomReticle").objectReferenceValue = reticle;
            // Match orientation defaults to WorldSpaceUp for Area, which is fine
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(area);
            Debug.Log("[VRLocomotionSetup] Teleportation Area configurada en: " + area.gameObject.name);
        }
        else
        {
            Debug.LogWarning("[VRLocomotionSetup] No se encontró un Rug/Mat para Teleportation Area. Añade uno y vuelve a ejecutar.");
        }

        // --- Section 5: Teleportation Anchors on small mats ---
        // Create two small mat anchors if they don't exist yet
        var matPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MatRoundBluePath);
        if (matPrefab == null) matPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MatBlackPath);

        // If the scene already contains the anchor mats configured in 1.2, just reconfigure them.
        var anchor1 = GameObject.Find("Mat_Rect_Black (Anchor 1)") ?? GameObject.Find("Teleport Anchor 1");
        var anchor2 = GameObject.Find("Mat_Rect_Black (Anchor 2)") ?? GameObject.Find("Teleport Anchor 2");

        if (anchor1 == null)
            anchor1 = InstantiateAnchor(matPrefab, "Teleport Anchor 1", new Vector3(-1.2f, 0f, 0.5f), Quaternion.Euler(0, 90, 0));
        if (anchor2 == null)
            anchor2 = InstantiateAnchor(matPrefab, "Teleport Anchor 2", new Vector3(1.2f, 0f, 0.5f), Quaternion.Euler(0, -90, 0));

        if (anchor1 != null) ConfigureAnchor(anchor1, teleportProvider, reticle);
        if (anchor2 != null) ConfigureAnchor(anchor2, teleportProvider, reticle);

        // Also configure any existing Mat_* instances (other than the main area) as anchors
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t == null) continue;
            if (!t.name.StartsWith("Mat_") && !t.name.StartsWith("Teleport Anchor")) continue;
            if (matBlack != null && t.gameObject == matBlack) continue; // this one is the Area
            if (t.GetComponent<TeleportationArea>() != null) continue;
            ConfigureAnchor(t.gameObject, teleportProvider, reticle);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[VRLocomotionSetup] Listo. Se completaron los apartados 3-6 de la sección 1.2 (Locomotion). Revisa la escena y ajusta posiciones/retícula si quieres.");
    }

    private static GameObject InstantiateAnchor(GameObject prefab, string name, Vector3 pos, Quaternion rot)
    {
        if (prefab == null)
        {
            Debug.LogWarning("[VRLocomotionSetup] No se encontró prefab de mat para crear " + name);
            return null;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        go.transform.position = pos;
        go.transform.rotation = rot;
        go.transform.localScale = Vector3.one;
        Undo.RegisterCreatedObjectUndo(go, "Create Teleport Anchor");
        return go;
    }

    private static void ConfigureAnchor(GameObject go, TeleportationProvider provider, GameObject reticle)
    {
        // Remove TeleportationArea if someone added it by mistake (anchors should be Anchor)
        var area = go.GetComponent<TeleportationArea>();
        // don't remove if it's the only one on purpose - but we guard by name above

        var anchor = go.GetComponent<TeleportationAnchor>();
        if (anchor == null) anchor = Undo.AddComponent<TeleportationAnchor>(go);

        var so = new SerializedObject(anchor);
        so.FindProperty("m_TeleportationProvider").objectReferenceValue = provider;
        // MatchOrientation = TargetUpAndForward (enum value 2 in XRI 3: None=0, WorldSpaceUp=1, TargetUp=2, TargetUpAndForward=3 depending on version)
        // We'll set by name to be safe.
        var matchProp = so.FindProperty("m_MatchOrientation");
        if (matchProp != null)
        {
            // Try to set to TargetUpAndForward
            SetEnumByName(matchProp, "TargetUpAndForward");
        }
        if (reticle != null)
            so.FindProperty("m_CustomReticle").objectReferenceValue = reticle;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(anchor);
        Debug.Log("[VRLocomotionSetup] Teleportation Anchor configurado: " + go.name);
    }

    private static void SetEnumByName(SerializedProperty prop, string name)
    {
        var names = prop.enumNames;
        for (int i = 0; i < names.Length; i++)
        {
            if (names[i] == name)
            {
                prop.enumValueIndex = i;
                return;
            }
        }
        Debug.LogWarning("[VRLocomotionSetup] No se encontró el enum '" + name + "' en " + prop.propertyPath);
    }

    private static GameObject FindOrCreateChild(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t != null) return t.gameObject;
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go;
    }

    private static void SetInputActionReference(SerializedObject so, string propertyName, InputActionReference reference, bool setNone)
    {
        var prop = so.FindProperty(propertyName);
        if (prop == null)
        {
            Debug.LogWarning("[VRLocomotionSetup] No se encontró la propiedad: " + propertyName);
            return;
        }

        var modeProp = prop.FindPropertyRelative("m_InputSourceMode");
        var refProp = prop.FindPropertyRelative("m_InputActionReference");

        if (setNone || reference == null)
        {
            if (modeProp != null) modeProp.enumValueIndex = 0; // Unused
            if (refProp != null) refProp.objectReferenceValue = null;
        }
        else
        {
            // InputSourceMode.InputActionReference = index of "InputActionReference" in enum
            if (modeProp != null) SetEnumByName(modeProp, "InputActionReference");
            if (refProp != null) refProp.objectReferenceValue = reference;
        }
    }

    private static InputActionReference FindActionReference(InputActionAsset asset, string actionNameOrId)
    {
        if (asset == null) return null;
        // actionNameOrId like "XRI Left Locomotion/Turn"
        var parts = actionNameOrId.Split('/');
        string mapName = parts.Length > 1 ? parts[0] : null;
        string actionName = parts.Length > 1 ? parts[1] : parts[0];

        InputAction action = null;
        if (mapName != null)
        {
            var map = asset.FindActionMap(mapName);
            if (map != null) action = map.FindAction(actionName);
        }
        if (action == null) action = asset.FindAction(actionName);
        if (action == null)
        {
            Debug.LogWarning("[VRLocomotionSetup] No se encontró la acción: " + actionNameOrId);
            return null;
        }

        // Find the InputActionReference sub-asset for this action
        var path = AssetDatabase.GetAssetPath(asset);
        var assets = AssetDatabase.LoadAllAssetsAtPath(path);
        foreach (var a in assets)
        {
            var aref = a as InputActionReference;
            if (aref != null && aref.action != null && aref.action.id == action.id)
                return aref;
        }

        // Fallback: try to create/reference via ScriptableObject (not always persisted) - better to warn
        Debug.LogWarning("[VRLocomotionSetup] No se encontró InputActionReference para: " + actionNameOrId + " (id: " + action.id + ")");
        return null;
    }
}
