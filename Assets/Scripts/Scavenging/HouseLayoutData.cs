using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace CatchUp
{
    public static class HouseLayoutData
    {
        public static Rect Bounds => new Rect(0f, 0f, ScavengingRules.HouseWidth, ScavengingRules.HouseHeight);
        public const float PlayerDiameter = 0.7f;
        public const float DoorWidth = 2.05f;

        public static Vector2 FromPlanPixels(Vector2 pixels) =>
            new Vector2(pixels.x, ScavengingRules.HouseHeight * ScavengingRules.PixelsPerUnit - pixels.y)
            / ScavengingRules.PixelsPerUnit;

        public static Vector2 Normalize(Vector2 world) =>
            new Vector2(Mathf.InverseLerp(Bounds.xMin, Bounds.xMax, world.x),
                Mathf.InverseLerp(Bounds.yMin, Bounds.yMax, world.y));

        // Trace the interior of house_floorplan_docx.png, excluding the image margin.
        private static float X(float x) => (x - 20f) / (1323f - 20f) * Bounds.width;
        private static float Y(float y) => (903f - y) / (903f - 105f) * Bounds.height;
        private static Vector2 Point(float x, float y) => new Vector2(X(x), Y(y));
        private static Rect Area(float left, float top, float right, float bottom) =>
            Rect.MinMaxRect(X(left), Y(bottom), X(right), Y(top));

        public static Rect ExitArea => Area(567, 870, 637, 903);

        internal static readonly (string Name, Rect Area, Color Tint)[] Rooms =
        {
            ("我的房間", Area(20, 105, 420, 413), new Color32(225, 196, 180, 255)),
            ("書房", Area(420, 105, 728, 413), new Color32(191, 212, 196, 255)),
            ("浴室", Area(728, 105, 980, 413), new Color32(174, 209, 223, 255)),
            ("爸媽房", Area(980, 105, 1323, 511), new Color32(213, 193, 217, 255)),
            ("走廊", Area(20, 413, 980, 511), new Color32(230, 219, 194, 255)),
            ("前陽台", Area(20, 511, 154, 903), new Color32(183, 212, 207, 255)),
            ("客廳", Area(154, 511, 532, 903), new Color32(225, 207, 176, 255)),
            ("餐廳", Area(532, 511, 669, 742), new Color32(231, 214, 176, 255)),
            ("玄關", Area(532, 742, 669, 903), new Color32(216, 195, 169, 255)),
            ("餐廳", Area(669, 511, 980, 903), new Color32(231, 214, 176, 255)),
            ("廚房", Area(980, 511, 1204, 903), new Color32(199, 216, 191, 255)),
            ("後陽台", Area(1204, 511, 1323, 903), new Color32(173, 204, 199, 255))
        };

        internal static readonly (bool Horizontal, float Axis, float From, float To, float[] Doors)[] Walls =
        {
            (true, Y(413), X(20), X(980), new[] { X(350), X(567), X(840) }),
            (false, X(420), Y(413), Y(105), System.Array.Empty<float>()),
            (false, X(728), Y(413), Y(105), System.Array.Empty<float>()),
            (false, X(980), Y(903), Y(105), new[] { Y(704), Y(466) }),
            (true, Y(511), X(980), X(1323), System.Array.Empty<float>()),
            (true, Y(511), X(20), X(154), System.Array.Empty<float>()),
            (false, X(154), Y(903), Y(511), new[] { Y(676) }),
            (false, X(1204), Y(903), Y(511), new[] { Y(704) })
        };

        internal static readonly (string Name, Rect Area)[] Furniture =
        {
            ("單人床", Area(35, 119, 168, 316)),
            ("床頭櫃", Area(175, 119, 231, 176)),
            ("書桌", Area(252, 119, 406, 183)),
            ("衣櫃", Area(35, 357, 196, 403)),
            ("書櫃", Area(434, 116, 602, 158)),
            ("電腦桌", Area(616, 116, 714, 249)),
            ("沙發床", Area(434, 330, 595, 375)),
            ("洗手台", Area(742, 119, 837, 176)),
            ("馬桶", Area(864, 116, 935, 206)),
            ("浴室置物架", Area(924, 218, 970, 261)),
            // Leave a walkable approach inside the bathroom doorway.
            ("淋浴間", Area(774, 302, 970, 372)),
            ("大衣櫃", Area(994, 116, 1309, 169)),
            ("雙人床", Area(1092, 231, 1309, 407)),
            ("梳妝台", Area(994, 231, 1043, 350)),
            ("曬衣架", Area(38, 540, 136, 572)),
            ("盆栽", Area(36, 849, 131, 888)),
            // Trim the cabinet collision around the front-balcony doorway.
            ("電視櫃", Area(164, 595, 208, 630)),
            ("電視櫃", Area(164, 723, 208, 806)),
            ("茶几", Area(280, 638, 378, 771)),
            ("沙發", Area(434, 582, 508, 799)),
            ("沙發", Area(315, 806, 508, 869)),
            ("鞋櫃", Area(623, 760, 666, 887)),
            ("傘桶", Area(530, 849, 570, 886)),
            ("餐桌", Area(749, 650, 906, 767)),
            ("餐椅", Area(766, 624, 805, 645)),
            ("餐椅", Area(850, 624, 889, 645)),
            ("餐椅", Area(766, 778, 805, 798)),
            ("餐椅", Area(850, 778, 889, 798)),
            ("餐椅", Area(714, 693, 749, 714)),
            ("餐椅", Area(910, 693, 948, 714)),
            ("零食櫃", Area(917, 525, 970, 631)),
            ("冰箱", Area(994, 525, 1093, 617)),
            ("水槽與檯面", Area(1137, 518, 1197, 655)),
            ("瓦斯爐與檯面", Area(1137, 750, 1197, 897)),
            ("洗衣機", Area(1218, 533, 1309, 624)),
            ("洗衣籃", Area(1248, 686, 1306, 753))
        };

        internal static readonly IReadOnlyDictionary<string, Rect> ContainerAreas =
            new Dictionary<string, Rect>
            {
                ["bedroom_drawer"] = Area(353, 130, 400, 174),
                ["bedroom_wardrobe"] = Area(35, 357, 196, 403),
                ["study_drawer"] = Area(663, 211, 710, 248),
                ["dining_snack_cabinet"] = Area(917, 525, 970, 631),
                ["entry_shoe_cabinet"] = Area(623, 760, 666, 887),
                ["kitchen_fridge"] = Area(994, 525, 1093, 617),
                ["rear_balcony_laundry_basket"] = Area(1248, 686, 1306, 753)
            };

        // Interaction anchors sit on the walkable side of the corresponding furniture.
        public static IReadOnlyDictionary<string, Vector2> Anchors { get; } =
            new ReadOnlyDictionary<string, Vector2>(new Dictionary<string, Vector2>
            {
                ["bathroom_shelf"] = Point(908, 252),
                ["bedroom_bed"] = Point(185, 234),
                ["bedroom_desk"] = Point(277, 199),
                ["bedroom_drawer"] = Point(376, 199),
                ["bedroom_wardrobe"] = Point(161, 341),
                ["bedside_cabinet"] = Point(204, 191),
                [ScavengingRules.PlayerStartPointId] = Point(210, 266),
                ["dining_snack_cabinet"] = Point(901, 577),
                ["dining_table"] = Point(828, 632),
                ["entry_shoe_cabinet"] = Point(607, 813),
                ["entry_umbrella_stand"] = Point(585, 861),
                ["front_balcony"] = Point(83, 711),
                [ScavengingRules.ExitPointId] = ExitArea.center,
                ["kitchen_fridge"] = Point(1051, 633),
                ["kitchen_sink"] = Point(1120, 632),
                ["living_behind_sofa"] = Point(526, 690),
                ["living_coffee_table"] = Point(325, 622),
                ["living_sofa"] = Point(417, 711),
                ["living_tv_cabinet"] = Point(224, 614),
                ["parents_vanity"] = Point(1059, 289),
                ["rear_balcony_laundry_basket"] = Point(1227, 734),
                ["study_bookcase_side"] = Point(486, 175),
                ["study_computer_desk"] = Point(599, 168),
                ["study_drawer"] = Point(687, 265),
                ["study_sofa_bed"] = Point(477, 313)
            });
    }
}
