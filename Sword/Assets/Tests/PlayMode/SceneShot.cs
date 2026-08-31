using System.Collections;
using System.IO;
using NUnit.Framework;
using Sword.Game;
using Sword.Ui;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Sword.Tests
{
    /// <summary>
    /// 메인 씬을 1080×1920 으로 찍어 PNG 로 남긴다. <b>검증이 아니라 눈으로 보려고</b> 있는 것이다.
    ///
    /// 배치로만 작업하면 «참조는 다 붙었고 테스트도 통과하는데 화면이 엉망»인 상태를 못 잡는다.
    /// 여기서 찍은 그림이 그 자리를 메운다.
    ///
    /// Canvas 가 Overlay 라 카메라에 안 담긴다. 그래서 찍는 동안만 ScreenSpaceCamera 로 바꿔
    /// RenderTexture 에 그리고 되돌린다 — 씬 파일은 안 건드린다(플레이 중 메모리에서만).
    ///
    /// 그래픽 장치가 없으면(-nographics) 조용히 건너뛴다.
    /// </summary>
    public class SceneShot
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const int Width = 1080;
        const int Height = 1920;

        static string OutFolder =>
            Path.Combine(Directory.GetParent(Application.dataPath)!.Parent!.FullName, "화면 확인");

        [UnityTest]
        public IEnumerator 메인_화면을_찍는다()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("그래픽 장치가 없다(-nographics) — 찍기를 건너뛴다");
                yield break;
            }

            new SaveSystem().Delete();
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;

            var main = Object.FindFirstObjectByType<MainScreen>();
            Assert.That(main, Is.Not.Null);

            Directory.CreateDirectory(OutFolder);

            // 1) 처음 화면
            yield return Shoot(main, "1-메인.png");

            // 2) 주문서를 좀 모으고 강화를 몇 번 — 숫자가 채워진 화면
            for (int i = 0; i < 400; i++) Tap(main);
            yield return null;
            yield return Shoot(main, "2-주문서.png");

            // 3) 전투 중
            main.challengeButton.onClick.Invoke();
            yield return null;
            yield return null;
            yield return Shoot(main, "3-전투.png");

            // 4) 파괴 팝업
            main.dialog.SetActive(true);
            yield return null;
            yield return Shoot(main, "4-파괴팝업.png");
            main.dialog.SetActive(false);

            new SaveSystem().Delete();
            Debug.Log($"[화면] 찍었다 → {OutFolder}");
        }

        static IEnumerator Shoot(MainScreen main, string fileName)
        {
            var canvas = main.GetComponent<Canvas>();
            var scaler = main.GetComponent<CanvasScaler>();

            var camGo = new GameObject("ShotCamera", typeof(Camera));
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.078f, 0.063f, 0.055f);
            cam.transform.position = new Vector3(0, 0, -100);

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32)
            { antiAliasing = 2 };
            cam.targetTexture = rt;

            // 찍는 동안만 카메라 모드로. 스케일러는 RT 크기가 아니라 실제 화면을 보므로
            // 배율을 손으로 1 로 고정해 1080×1920 그대로 나오게 한다.
            var mode = canvas.renderMode;
            var scaleMode = scaler.uiScaleMode;
            float scale = canvas.scaleFactor;

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;

            // ⚠ 배치 모드에서는 WaitForEndOfFrame 이 영영 안 돌아온다. 프레임을 그냥 흘린다.
            Canvas.ForceUpdateCanvases();
            yield return null;
            Canvas.ForceUpdateCanvases();

            cam.Render();

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var shot = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            shot.Apply();
            RenderTexture.active = prev;

            File.WriteAllBytes(Path.Combine(OutFolder, fileName), shot.EncodeToPNG());
            Object.DestroyImmediate(shot);

            // 되돌린다
            canvas.renderMode = mode;
            canvas.worldCamera = null;
            scaler.uiScaleMode = scaleMode;
            canvas.scaleFactor = scale;

            cam.targetTexture = null;
            Object.DestroyImmediate(camGo);
            rt.Release();
            Object.DestroyImmediate(rt);

            yield return null;
        }

        static void Tap(MainScreen main) =>
            main.backgroundTap.OnPointerDown(
                new UnityEngine.EventSystems.PointerEventData(
                    UnityEngine.EventSystems.EventSystem.current)
                { position = new Vector2(Screen.width * 0.5f, Screen.height * 0.62f) });
    }
}
