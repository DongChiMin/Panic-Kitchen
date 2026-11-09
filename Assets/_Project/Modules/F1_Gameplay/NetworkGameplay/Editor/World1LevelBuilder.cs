// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Collections.Generic;
using Unity.Netcode;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Bảng ký hiệu lưới level + tra station prefab. Level (Tutorial, World 1) dựng bởi <see cref="KitchenLevelBuilder"/>.
    ///
    /// Quy ước lưới (hàng 0 = phía sau/gần quầy giao, cột giữa = tâm map; người chơi spawn quanh gốc tọa độ nên
    /// vùng giữa nên để trống):
    ///   . trống   # CounterTop   q CounterTop spawn đĩa sẵn   c ChoppingBoard   S Stove(+Pot)   F Stove(+Pan)   KK Sink(2 ô)   P PlateStation   DD Delivery(2 ô)   T TrashCan
    ///   l Lettuce   t Tomato   r Carrot   u Cucumber   b Bun   m Meat   h Cheese   f Fish   w Prawn   i Rice   n Seaweed   a Pasta  (crate)
    /// </summary>
    public static class World1LevelBuilder
    {
        public const float Cell = 1.55f;
        // z của hàng 0 (hàng tường sau, chỉ có DeliveryCounter) — cố định cho mọi level để tường environment dùng chung khớp cửa sổ giao món.
        public const float WallRowZ = 5.15f;

        internal static readonly Dictionary<char, string> StationByChar = new Dictionary<char, string>
        {
            { '#', "CounterTop" }, { 'q', "CounterTop_isSpawn_HoldPoint" }, { 'c', "ChoppingBoard" }, { 'S', "StoveStation" }, { 'F', "StoveStation" }, { 'K', "SinkStation" },
            { 'P', "PlateStation" }, { 'D', "DeliveryCounter_scale" }, { 'T', "TrashCan" },
            { 'l', "IngredientCrate_Lettuce" }, { 't', "IngredientCrate_Tomato" }, { 'r', "IngredientCrate_Carrot" }, { 'u', "IngredientCrate_Cucumber" },
            { 'b', "IngredientCrate_Bun" }, { 'm', "IngredientCrate_Meat" }, { 'h', "IngredientCrate_Cheese" },
            { 'f', "IngredientCrate_Fish" }, { 'w', "IngredientCrate_Prawn" }, { 'i', "IngredientCrate_Rice" }, { 'n', "IngredientCrate_Seaweed" }, { 'a', "IngredientCrate_Pasta" },
        };

        internal static Dictionary<string, NetworkObject> BuildStationLookup()
        {
            var map = new Dictionary<string, NetworkObject>();
            foreach (var list in NetworkPrefabRegistration.FindAllLists())
            {
                foreach (var np in list.PrefabList)
                {
                    if (np.Prefab == null) continue;
                    var no = np.Prefab.GetComponent<NetworkObject>();
                    if (no != null) map[np.Prefab.name] = no;
                }
            }
            return map;
        }

        // Station sát tường quay lưng ra ngoài (cột trái, cột phải, hàng dưới); station giữa bếp (đảo) giữ hướng gốc.
        // Thùng nguyên liệu không xoay để icon trên nắp luôn đứng thẳng với camera.
        internal static float FacingYaw(char ch, int r, int c, int rows, int cols)
        {
            if ("ltrubmhfwina".IndexOf(ch) >= 0) return 0f;
            if (r == rows - 1) return 180f;
            if (c == 0) return -90f;
            if (c == cols - 1) return 90f;
            return 0f;
        }
    }
}
