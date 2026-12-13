using System.Collections;
using FishingGame.Core;
using FishingGame.Data;
using FishingGame.Fishing;
using FishingGame.World;
using UnityEngine;

namespace FishingGame.DevTools
{
    /// <summary>Chạy với tham số -selftest: tự đi ra mép nước, quăng câu, chụp ảnh vào thư mục shots (dùng để kiểm tra bản build).</summary>
    public class SelfTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-selftest") < 0) return;
            new GameObject("SelfTest").AddComponent<SelfTest>();
        }

        private IEnumerator Start()
        {
            var dir = System.IO.Path.Combine(Application.dataPath, "..", "shots");
            System.IO.Directory.CreateDirectory(dir);
            void Shot(string n) => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, n + ".png"));

            var menu = FindObjectOfType<FishingGame.UI.GameMenuUI>();
            yield return new WaitForSecondsRealtime(1.5f);
            Shot("m1_title");
            yield return new WaitForSecondsRealtime(0.4f);
            menu.OpenSettings();
            yield return new WaitForSecondsRealtime(0.4f);
            Shot("m2_volume");
            yield return new WaitForSecondsRealtime(0.4f);
            menu.StartGame();

            var map = FindObjectOfType<MapManager>();
            var player = FindObjectOfType<TopDownPlayer>();
            var fishing = FindObjectOfType<FishingController>();
            var minigame = FindObjectOfType<FishingMinigame>();
            yield return new WaitForSeconds(1f);
            Shot("0_start");
            yield return new WaitForSeconds(0.5f);

            map.Load("bai_bien_1", "plaza");
            yield return null;
            var d = map.Current;
            bool done = false;
            for (int row = d.height / 2; row < d.height - 1 && !done; row++)
                for (int x = 1; x < d.width - 1 && !done; x++)
                    if (d.IsWater(x + 1, row) && !d.IsWater(x, row) && !d.IsBlocked(x, row))
                    {
                        player.transform.position = map.CellCenter(x, row);
                        player.Face(TopDownPlayer.Facing.Right);
                        done = true;
                    }
            yield return new WaitForSeconds(1f);
            Shot("1_idle");
            fishing.Cast();
            yield return new WaitForSeconds(0.25f); Shot("2_cast_a");
            yield return new WaitForSeconds(0.25f); Shot("3_cast_b");
            yield return new WaitForSeconds(0.8f); Shot("4_wait");
            float t = 0;
            while (fishing.State != FishingState.Bite && t < 8f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.15f); Shot("5_bite");
            var cam = Camera.main;
            minigame.Begin(Resources.FindObjectsOfTypeAll<FishData>()[0]);
            var en = FindObjectOfType<FishingGame.Core.FishingEnergy>();
            for (int i = 0; i < 40; i++) { en.Pull(0.05f); yield return null; }   // giả lập giữ nút kéo ~2s
            yield return new WaitForSeconds(0.8f);
            Shot("6_reel");

            // balo: thêm vài con cá rồi mở bằng phím tắt (giả lập bằng cách gọi hàm)
            var bag = FindObjectOfType<FishingGame.Inventory.Backpack>();
            var fishAll = Resources.FindObjectsOfTypeAll<FishData>();
            System.Array.Sort(fishAll, (a, b) => string.CompareOrdinal(a.id, b.id));
            for (int i = 0; i < fishAll.Length; i += 3) bag.Add(fishAll[i], 1 + i % 4);
            yield return new WaitForSeconds(0.3f);
            FindObjectOfType<FishingGame.UI.BackpackUI>().Toggle();
            var legend = System.Array.Find(fishAll, x => x.id == "fish_45");
            if (legend != null) { bag.Add(legend, 1, FishQuality.Gold, 112); FindObjectOfType<FishingGame.UI.BackpackUI>().SelectFish(legend); }
            yield return new WaitForSeconds(0.6f);
            Shot("7_backpack");
            FindObjectOfType<FishingGame.UI.BackpackUI>().Toggle();

            // đi vào tiệm Pierre's bằng chính cửa ở làng
            map.Load("lang", "pierre_door");
            yield return new WaitForSeconds(0.8f);
            Shot("8_door");
            yield return new WaitForSeconds(0.3f);
            player.transform.position += new Vector3(0f, 1f, 0f);        // bước vào ô cửa
            yield return new WaitForSeconds(0.8f);
            Debug.Log("SELFTEST_MAP " + map.Current.id);
            Shot("9_inside");
            yield return new WaitForSeconds(0.3f);
            player.transform.position = map.CellCenter(3, 6);            // trước quầy
            yield return new WaitForSeconds(0.6f);
            Debug.Log("SELFTEST_CANTALK " + FishingGame.UI.ShopUI.CanTalk);
            Shot("10_counter");
            yield return new WaitForSeconds(0.3f);
            var shop = FindObjectOfType<FishingGame.UI.ShopUI>();
            shop.Open();
            yield return new WaitForSeconds(0.5f);
            Shot("11_buy");
            yield return new WaitForSeconds(0.3f);
            shop.ShowSellTab();
            yield return new WaitForSeconds(0.5f);
            Shot("12_sell");
            yield return new WaitForSeconds(0.3f);
            shop.Close();
            FindObjectOfType<FishingGame.UI.StatsPanelUI>().Toggle();
            yield return new WaitForSeconds(0.5f);
            Shot("13_nostats");
            yield return new WaitForSeconds(0.3f);
            FindObjectOfType<FishingGame.UI.StatsPanelUI>().Toggle();
            menu.OpenPause();
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("m3_pause");
            yield return new WaitForSecondsRealtime(0.4f);
            Debug.Log("SELFTEST_DONE");
            Application.Quit();
        }
    }
}
