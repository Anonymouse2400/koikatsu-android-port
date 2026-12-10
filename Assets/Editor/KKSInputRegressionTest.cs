using System;
using System.Reflection;
using CustomUtility;
using UnityEngine;
using UnityEngine.EventSystems;

public static class KKSInputRegressionTest
{
    public static void Run()
    {
        TestTranslation();
        TestGuideCameraLock();
        TestGuideRotationDrag();
        UnityEngine.Debug.Log("KKS_INPUT_LOCALIZATION_SELFTEST_OK");
    }

    private static void TestTranslation()
    {
        if (KksJapaneseTranslator.Count < 1000)
        {
            throw new Exception("runtime translation map is not loaded");
        }

        string value;
        if (!KksJapaneseTranslator.TryTranslate("髪", out value) || value != "头发")
        {
            throw new Exception("core translation failed: " + value);
        }

        const string dialogue = "“诶，恋人有时会叫作‘ウムヤー’之类的……但色色还是一样的哦～”";
        if (!KksJapaneseTranslator.TryTranslate(dialogue, out value)
            || KksJapaneseTranslator.ContainsJapanese(value))
        {
            throw new Exception("inline translation failed: " + value);
        }

        if (!KksJapaneseTranslator.TryTranslate("よっちゃん", out value) || value != "小夜")
        {
            throw new Exception("mapped inline value failed: " + value);
        }

        if (!KksJapaneseTranslator.TryTranslate("だいしゅきホールド", out value)
            || KksJapaneseTranslator.ContainsJapanese(value))
        {
            throw new Exception("nested inline translation failed: " + value);
        }
    }

    private static void TestGuideCameraLock()
    {
        GameObject go = new GameObject("KKS_GuideCameraLock_Test");
        go.SetActive(false);
        try
        {
            CameraControl_Ver2 camera = go.AddComponent<CameraControl_Ver2>();
            BaseCameraControl_Ver2.NoCtrlFunc original = null;
            camera.NoCtrlCondition = original;
            KksMobileInput.GuideCameraLock cameraLock = new KksMobileInput.GuideCameraLock();
            cameraLock.Acquire(camera);
            if (camera.NoCtrlCondition == null || !camera.NoCtrlCondition())
            {
                throw new Exception("guide camera lock was not acquired");
            }
            cameraLock.Release();
            if (camera.NoCtrlCondition != original)
            {
                throw new Exception("guide camera lock was not restored");
            }
            cameraLock.Release();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    private static void TestGuideRotationDrag()
    {
        GameObject cameraGo = new GameObject("KKS_GuideRotation_Camera");
        Camera camera = cameraGo.AddComponent<Camera>();
        cameraGo.tag = "MainCamera";
        cameraGo.transform.position = new Vector3(5f, 2f, -10f);
        cameraGo.transform.LookAt(Vector3.zero);

        GameObject guideRoot = new GameObject("KKS_GuideRotation_Root");
        guideRoot.SetActive(false);
        GameObject guideAxis = new GameObject("KKS_GuideRotation_Axis");
        guideAxis.transform.SetParent(guideRoot.transform, false);

        try
        {
            CustomGuideObject guideObject = guideRoot.AddComponent<CustomGuideObject>();
            guideObject.ccv2 = cameraGo.AddComponent<CameraControl_Ver2>();
            guideObject.isDrag = false;
            CustomGuideRotation rotation = guideAxis.AddComponent<CustomGuideRotation>();
            rotation.guideObject = guideObject;
            FieldInfo cameraField = typeof(CustomGuideRotation).GetField(
                "m_Camera", BindingFlags.Instance | BindingFlags.NonPublic);
            if (cameraField != null)
            {
                cameraField.SetValue(rotation, camera);
            }

            PointerEventData down = new PointerEventData(null);
            down.position = new Vector2(400f, 300f);
            rotation.OnPointerDown(down);
            rotation.OnInitializePotentialDrag(down);

            PointerEventData drag = new PointerEventData(null);
            drag.position = new Vector2(460f, 340f);
            drag.delta = new Vector2(60f, 40f);
            rotation.OnDrag(drag);

            if (guideObject.amount.rotation == Vector3.zero)
            {
                throw new Exception("guide rotation drag produced no rotation; isDrag="
                    + guideObject.isDrag + " camera=" + (camera != null)
                    + " rotation=" + guideObject.amount.rotation);
            }
            rotation.OnEndDrag(drag);
            if (guideObject.isDrag)
            {
                throw new Exception("guide rotation drag state was not cleared");
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(guideRoot);
            UnityEngine.Object.DestroyImmediate(cameraGo);
        }
    }
}
