using System.Collections.Generic;
using BustWars.Core.Match;
using UnityEngine;

namespace BustWars.Editor
{
    /// <summary>
    /// M6: the little legionnaire (GDD section 11, mockup docs/art/players_lineup.png): bulging eyes, metal
    /// helmet with a big team plume, tunic, cape and skirt. 1.8 m to the top of the helmet like the hit zone;
    /// only the plume goes over it. Feet at the origin, looking along +Z.
    /// </summary>
    public static class LegionnaireBuilder
    {
        public sealed class Parts
        {
            public Transform Body, LeftLeg, RightLeg, LeftArm, RightArm, Cape;
            public readonly List<Renderer> Renderers = new List<Renderer>();
            public readonly List<Object> BlueSigns = new List<Object>(), OrangeSigns = new List<Object>();
        }

        public static Parts Build(Transform parent, string meshPrefix, Material cloth, Material darkCloth)
        {
            Material skin = GreyboxKit.GetMaterial("Legion_Skin", new Color(0.95f, 0.89f, 0.78f));
            Material metal = GreyboxKit.GetMaterial("Legion_Metal", new Color(0.73f, 0.75f, 0.79f));
            Material leather = GreyboxKit.GetMaterial("Legion_Leather", new Color(0.42f, 0.26f, 0.15f));
            Material legs = GreyboxKit.GetMaterial("Legion_Legs", new Color(0.25f, 0.25f, 0.28f));
            Material white = GreyboxKit.GetMaterial("Eye_White", Color.white);
            Material black = GreyboxKit.GetMaterial("Eye_Pupil", new Color(0.05f, 0.05f, 0.06f));
            Material gold = GreyboxKit.GetMaterial("Greybox_Gold", new Color(0.98f, 0.8f, 0.08f));

            var p = new Parts();
            p.Body = new GameObject("Legionnaire").transform;
            p.Body.SetParent(parent, false);

            var torso = new LowPolyModel()
                .Frustum(darkCloth, new Vector3(0f, 0.5f, 0f), 0.36f, 0.31f, 0.28f, 10)
                .Frustum(cloth, new Vector3(0f, 0.83f, 0f), 0.32f, 0.31f, 0.42f, 10)
                .Frustum(cloth, new Vector3(0f, 1.1f, 0f), 0.31f, 0.18f, 0.12f, 10)
                .Frustum(leather, new Vector3(0f, 0.64f, 0f), 0.335f, 0.335f, 0.08f, 10)
                .Box(gold, new Vector3(0f, 0.64f, 0.33f), new Vector3(0.13f, 0.1f, 0.05f), default, 0.015f)
                .Frustum(metal, new Vector3(0f, 0.96f, 0f), 0.33f, 0.33f, 0.06f, 10)
                .Build(p.Body, "Torso", meshPrefix + "Torso");
            p.Renderers.Add(torso);

            // Head: bulging eyes under the helmet, and the plume from front to back.
            var head = new LowPolyModel()
                .Ball(skin, Vector3.zero, Vector3.one * 0.31f, 10, 7)
                .Ball(metal, new Vector3(0f, 0.03f, -0.01f), new Vector3(0.345f, 0.32f, 0.345f), 10, 4, 0f)
                .Arc(metal, new Vector3(0f, 0.05f, 0f), 0.345f, 0.035f, 360f, 12, 4, new Vector3(90f, 0f, 0f))
                .Box(metal, new Vector3(0.31f, -0.09f, 0.04f), new Vector3(0.06f, 0.26f, 0.2f), default, 0.02f)
                .Box(metal, new Vector3(-0.31f, -0.09f, 0.04f), new Vector3(0.06f, 0.26f, 0.2f), default, 0.02f)
                .Ball(white, new Vector3(0.115f, -0.02f, 0.27f), Vector3.one * 0.11f)
                .Ball(white, new Vector3(-0.115f, -0.02f, 0.27f), Vector3.one * 0.11f)
                .Ball(black, new Vector3(0.1f, -0.03f, 0.365f), Vector3.one * 0.045f, 6, 4)
                .Ball(black, new Vector3(-0.115f, -0.015f, 0.37f), Vector3.one * 0.045f, 6, 4) // a bit lost, on purpose
                .Frustum(gold, new Vector3(0f, 0.37f, 0f), 0.06f, 0.04f, 0.1f, 6)
                .Arc(cloth, new Vector3(0f, 0.3f, -0.03f), 0.24f, 0.085f, 180f, 8, 5, new Vector3(0f, 90f, 0f), new Vector3(1f, 1.15f, 1f))
                .Build(p.Body, "Head", meshPrefix + "Head", new Vector3(0f, 1.45f, 0f));
            p.Renderers.Add(head);

            p.LeftArm = Limb(p, p.Body, "Arm_L", new Vector3(-0.36f, 1.04f, 0f), Arm(cloth, skin), meshPrefix + "Arm");
            p.RightArm = Limb(p, p.Body, "Arm_R", new Vector3(0.36f, 1.04f, 0f), Arm(cloth, skin), meshPrefix + "Arm");
            p.LeftLeg = Limb(p, parent, "Leg_L", new Vector3(-0.15f, 0.42f, 0f), Leg(legs, leather), "Legion_Leg");
            p.RightLeg = Limb(p, parent, "Leg_R", new Vector3(0.15f, 0.42f, 0f), Leg(legs, leather), "Legion_Leg");
            p.Cape = Limb(p, p.Body, "Cape", new Vector3(0f, 1.1f, -0.29f), new LowPolyModel()
                .Box(darkCloth, new Vector3(0f, -0.4f, -0.02f), new Vector3(0.56f, 0.82f, 0.04f), default, 0.015f), meshPrefix + "Cape");
            p.Cape.localRotation = Quaternion.Euler(10f, 0f, 0f);
            return p;
        }

        /// <summary>
        /// The team sign in white on the chest and on the cape: flat, so the silhouette stays the same for both
        /// teams. LegionnaireLook shows the right ones.
        /// </summary>
        public static void AddTeamSigns(Parts p)
        {
            Material white = GreyboxKit.GetMaterial("Eye_White", Color.white);
            foreach (Team team in new[] { Team.Blue, Team.Orange })
            {
                List<Object> signs = team == Team.Blue ? p.BlueSigns : p.OrangeSigns;
                Renderer chest = TeamSigns.Add(new LowPolyModel(), white, team, Vector3.zero, 0.085f, 0.018f)
                    .Build(p.Body, "ChestSign_" + team, "Legion_ChestSign_" + team, new Vector3(0f, 0.82f, 0.305f));
                Renderer back = TeamSigns.Add(new LowPolyModel(), white, team, Vector3.zero, 0.16f, 0.026f)
                    .Build(p.Cape, "CapeSign_" + team, "Legion_CapeSign_" + team, new Vector3(0f, -0.36f, -0.04f));
                p.Renderers.Add(chest);
                p.Renderers.Add(back);
                signs.Add(chest.gameObject);
                signs.Add(back.gameObject);
            }
        }

        private static LowPolyModel Arm(Material cloth, Material skin) => new LowPolyModel()
            .Ball(cloth, Vector3.zero, Vector3.one * 0.095f, 8, 5)
            .Frustum(cloth, new Vector3(0f, -0.16f, 0f), 0.075f, 0.09f, 0.32f, 8)
            .Ball(skin, new Vector3(0f, -0.38f, 0f), Vector3.one * 0.1f, 8, 5);

        private static LowPolyModel Leg(Material cloth, Material leather) => new LowPolyModel()
            .Frustum(cloth, new Vector3(0f, -0.18f, 0f), 0.085f, 0.1f, 0.4f, 8)
            .Box(leather, new Vector3(0f, -0.385f, 0.04f), new Vector3(0.17f, 0.07f, 0.28f), default, 0.02f);

        private static Transform Limb(Parts p, Transform parent, string name, Vector3 at, LowPolyModel model, string mesh)
        {
            Renderer r = model.Build(parent, name, mesh, at);
            p.Renderers.Add(r);
            return r.transform;
        }
    }
}
