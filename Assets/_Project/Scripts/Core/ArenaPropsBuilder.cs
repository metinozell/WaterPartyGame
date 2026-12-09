using System.Collections.Generic;
using UnityEngine;

namespace WaterParty.Core
{
    public static class ArenaPropsBuilder
    {
        public static void BuildPartyStadiumFrame(Transform p, List<Transform> dancers, bool includeDancers)
        {
            Material orangeNeon = ProceduralSurfaceTextures.GetGlow("OrangeGoalGlow", new Color(1f, 0.45f, 0.10f));
            Material blueNeon = ProceduralSurfaceTextures.GetGlow("BlueGoalGlow", new Color(0.14f, 0.78f, 1f));
            Material whiteTrim = ProceduralSurfaceTextures.GetSolid("StadiumTrim", new Color(0.96f, 0.98f, 1f), 0.7f);

            // Parlayan kale direkleri ve ust kirisleri (topun girmesini hicbir sekilde engellemez)
            BuildGoalArch(p, -15.4f, orangeNeon, whiteTrim);
            BuildGoalArch(p, 15.4f, blueNeon, whiteTrim);

            // Yuvarlatilmis kose tamponlari (top ve oyuncularin koselerde sikismasini onler)
            Vector3[] corners =
            {
                new Vector3(-16.2f, 0.75f, -10.2f),
                new Vector3(-16.2f, 0.75f, 10.2f),
                new Vector3(16.2f, 0.75f, -10.2f),
                new Vector3(16.2f, 0.75f, 10.2f)
            };
            for (int i = 0; i < corners.Length; i++)
            {
                var bumper = Cyl(p, corners[i], new Vector3(2.4f, 0.75f, 2.4f), i < 2 ? orangeNeon : blueNeon, true, false);
                Cyl(bumper.transform, new Vector3(0f, 1.05f, 0f), new Vector3(1.04f, 0.12f, 1.04f), whiteTrim, false, false);
            }

            // Tepede renkli parti bayraklari (festive bunting)
            Color[] flagCols = { new Color(1f, 0.35f, 0.25f), new Color(1f, 0.85f, 0.15f), new Color(0.18f, 0.85f, 1f), new Color(0.35f, 0.92f, 0.45f), new Color(0.95f, 0.35f, 0.85f) };
            for (int f = 0; f < 16; f++)
            {
                float t = (f + 0.5f) / 16f;
                float x = Mathf.Lerp(-15.5f, 15.5f, t);
                float sag = Mathf.Sin(t * Mathf.PI) * 1.1f;
                Material fm = ProceduralSurfaceTextures.GetGlow("Flag_" + (f % flagCols.Length), flagCols[f % flagCols.Length]);
                var flag = Box(p, new Vector3(x, 6.4f - sag, 0f), new Vector3(0.55f, 0.75f, 0.10f), fm, false, false);
                flag.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }

            if (!includeDancers) return; // Saha disinda ziplamali sisme parti danscilari
            Vector3[] dancerPos = { new Vector3(-12f, 0f, -13.2f), new Vector3(0f, 0f, -13.2f), new Vector3(12f, 0f, -13.2f), new Vector3(-12f, 0f, 13.2f), new Vector3(12f, 0f, 13.2f) };
            for (int i = 0; i < dancerPos.Length; i++)
            {
                Material dm = ProceduralSurfaceTextures.GetSolid("Dancer_" + i, flagCols[i % flagCols.Length], 0.6f);
                var body = Cyl(p, dancerPos[i] + new Vector3(0f, 1.6f, 0f), new Vector3(0.95f, 1.6f, 0.95f), dm, false, false);
                Sphere(body.transform, new Vector3(0f, 1.15f, 0f), new Vector3(1.15f, 0.75f, 1.15f), dm, false);
                dancers.Add(body.transform);
            }
        }

                private static void BuildGoalArch(Transform p, float xPos, Material glowMat, Material trimMat)
        {
            float dir = Mathf.Sign(xPos);
            Box(p, new Vector3(xPos, 1.75f, -3.45f), new Vector3(0.38f, 3.5f, 0.38f), glowMat, false, false);
            Box(p, new Vector3(xPos, 1.75f, 3.45f), new Vector3(0.38f, 3.5f, 0.38f), glowMat, false, false);
            Box(p, new Vector3(xPos, 3.55f, 0f), new Vector3(0.42f, 0.38f, 7.28f), glowMat, false, false);
            Box(p, new Vector3(xPos, 0.04f, 0f), new Vector3(0.38f, 0.04f, 6.9f), trimMat, false, false);

            // Kale arka filesi (gorsel derinlik saglar, topu engellemez)
            float backX = xPos + dir * 1.15f;
            Box(p, new Vector3(backX, 1.75f, -3.45f), new Vector3(0.14f, 3.4f, 0.14f), trimMat, false, false);
            Box(p, new Vector3(backX, 1.75f, 3.45f), new Vector3(0.14f, 3.4f, 0.14f), trimMat, false, false);
            Box(p, new Vector3(backX, 3.45f, 0f), new Vector3(0.14f, 0.14f, 6.9f), trimMat, false, false);
            for (float z = -3.0f; z <= 3.0f; z += 0.75f)
                Box(p, new Vector3(backX, 1.75f, z), new Vector3(0.05f, 3.4f, 0.05f), trimMat, false, false);
            for (float y = 0.6f; y <= 3.0f; y += 0.6f)
                Box(p, new Vector3(backX, y, 0f), new Vector3(0.05f, 0.05f, 6.9f), trimMat, false, false);
        }

        public static void BuildCarWash(Transform p, List<Transform> spinners)
        {
            Material bluePipe = ProceduralSurfaceTextures.GetSolid("CWBlue", new Color(0.08f, 0.76f, 0.98f), 0.78f, 0.2f);
            Material orangeBrush = ProceduralSurfaceTextures.GetSolid("CWOrange", new Color(1f, 0.45f, 0.12f), 0.50f);
            Material foam = ProceduralSurfaceTextures.GetSolid("CWFoam", new Color(0.97f, 0.99f, 1f), 0.35f);
            Material darkMetal = ProceduralSurfaceTextures.GetSolid("CWMetal", new Color(0.22f, 0.26f, 0.32f), 0.8f, 0.8f);
            Material duckYellow = ProceduralSurfaceTextures.GetSolid("DuckYellow", new Color(1f, 0.86f, 0.10f), 0.75f);
            Material duckOrange = ProceduralSurfaceTextures.GetSolid("DuckBeak", new Color(1f, 0.42f, 0.08f), 0.6f);

            // Orta tahliye izgarasi
            Box(p, new Vector3(0f, 0.015f, 0f), new Vector3(2.2f, 0.02f, 13.5f), darkMetal, false);
            for (float z = -6.2f; z <= 6.2f; z += 0.55f)
                Box(p, new Vector3(0f, 0.028f, z), new Vector3(1.9f, 0.015f, 0.16f), ProceduralSurfaceTextures.GetBrushedSteel(), false);

            // 3 adet genis yikama kemeri ve sarkit bez seritler
            foreach (float z in new[] { -8.8f, 0f, 8.8f })
            {
                Box(p, new Vector3(-7.6f, 2.3f, z), new Vector3(0.45f, 4.6f, 0.45f), bluePipe, false);
                Box(p, new Vector3(7.6f, 2.3f, z), new Vector3(0.45f, 4.6f, 0.45f), bluePipe, false);
                Box(p, new Vector3(0f, 4.6f, z), new Vector3(15.6f, 0.45f, 0.50f), bluePipe, false);
                if (z != 0f)
                {
                    for (int i = -9; i <= 9; i++)
                    {
                        if (Mathf.Abs(i) < 2) continue;
                        Box(p, new Vector3(i * 0.72f, 3.7f, z), new Vector3(0.26f, 1.35f, 0.06f), i % 2 == 0 ? bluePipe : foam, false);
                    }
                }
            }

            // Orantili donen yikama fircalari
            foreach (float z in new[] { -5.4f, 5.4f })
            {
                var core = Cyl(p, new Vector3(0f, 1.25f, z), new Vector3(1.25f, 1.25f, 1.25f), orangeBrush, true);
                spinners.Add(core.transform);
                Cyl(core.transform, new Vector3(0f, 1.05f, 0f), new Vector3(1.35f, 0.14f, 1.35f), darkMetal, false);
                Cyl(core.transform, new Vector3(0f, -0.95f, 0f), new Vector3(1.35f, 0.12f, 1.35f), darkMetal, false);
                for (int a = 0; a < 8; a++)
                {
                    var blade = Box(core.transform, Vector3.zero, new Vector3(1.95f, 0.85f, 0.10f), a % 2 == 0 ? orangeBrush : foam, false);
                    blade.transform.localRotation = Quaternion.Euler(0f, a * 22.5f, 0f);
                }
            }

            // Kopuk yiginlari ve dev sari banyo ordekleri
            Vector3[] duckSpots = { new Vector3(-11.5f, 0f, -7.8f), new Vector3(11.5f, 0f, 7.8f) };
            foreach (Vector3 dPos in duckSpots)
            {
                Sphere(p, dPos + new Vector3(0f, 0.25f, 0f), new Vector3(2.2f, 0.75f, 2.2f), foam);
                Sphere(p, dPos + new Vector3(0f, 0.85f, 0f), new Vector3(1.25f, 0.95f, 1.55f), duckYellow);
                Sphere(p, dPos + new Vector3(0f, 1.48f, 0.42f), new Vector3(0.85f, 0.82f, 0.85f), duckYellow);
                Box(p, dPos + new Vector3(0f, 1.42f, 0.92f), new Vector3(0.45f, 0.18f, 0.42f), duckOrange, false);
            }

            // Dis cadde ve renkli arabalar
            Material asphalt = ProceduralSurfaceTextures.GetAsphalt();
            Material lineMat = ProceduralSurfaceTextures.GetSolid("RoadLine", new Color(0.98f, 0.84f, 0.18f), 0.3f);
            Material cityMat = ProceduralSurfaceTextures.GetSolid("CityBldg", new Color(0.62f, 0.76f, 0.90f), 0.3f);
            Color[] carCols = { new Color(0.98f, 0.28f, 0.22f), new Color(1f, 0.80f, 0.14f), new Color(0.22f, 0.84f, 0.48f) };

            Box(p, new Vector3(0f, -0.35f, 0f), new Vector3(115f, 0.2f, 115f), asphalt, false, false);
            for (float x = -44f; x <= 44f; x += 6f)
                Box(p, new Vector3(x, -0.23f, 19f), new Vector3(3.4f, 0.04f, 0.38f), lineMat, false, false);

            for (int i = 0; i < 3; i++)
            {
                Vector3 cPos = new Vector3(-16f + i * 13f, 0.45f, 19f);
                Material cm = ProceduralSurfaceTextures.GetSolid("ExtCar_" + i, carCols[i], 0.78f);
                Box(p, cPos, new Vector3(4.5f, 1.15f, 2.1f), cm, false, false);
                Box(p, cPos + new Vector3(-0.2f, 0.88f, 0f), new Vector3(2.4f, 0.88f, 1.85f), cm, false, false);
            }

            for (int i = -4; i <= 4; i++)
            {
                float h = 11f + Mathf.Abs(i * 3) % 10;
                Box(p, new Vector3(i * 12.5f, h * 0.5f - 0.3f, 44f), new Vector3(8.5f, h, 7f), cityMat, false, false);
            }
        }
        public static void BuildKitchen(Transform p)
        {
            Material steel = ProceduralSurfaceTextures.GetBrushedSteel();
            Material soup = ProceduralSurfaceTextures.GetBoilingSoup();
            Material darkIron = ProceduralSurfaceTextures.GetSolid("StoveIron", new Color(0.18f, 0.19f, 0.22f), 0.4f, 0.6f);
            Material gasFlame = ProceduralSurfaceTextures.GetGlow("GasFlame", new Color(0.14f, 0.78f, 1f));
            Material woodLadle = ProceduralSurfaceTextures.GetShipWood();
            Material carrot = ProceduralSurfaceTextures.GetSolid("Carrot", new Color(1f, 0.48f, 0.10f), 0.4f);
            Material herb = ProceduralSurfaceTextures.GetSolid("Herb", new Color(0.20f, 0.78f, 0.24f), 0.3f);
            Material wallMat = ProceduralSurfaceTextures.GetKitchenWall();
            Material frameMat = ProceduralSurfaceTextures.GetSolid("WinFrame", new Color(0.99f, 0.99f, 1f), 0.6f);
            Material toasterTeal = ProceduralSurfaceTextures.GetSolid("ToasterTeal", new Color(0.20f, 0.82f, 0.78f), 0.82f, 0.2f);
            Material toastCrust = ProceduralSurfaceTextures.GetSolid("ToastCrust", new Color(0.86f, 0.56f, 0.22f), 0.2f);

            // Kuzey duvarinda panoramik camli mutfak penceresi (z = 11.25f)
            Box(p, new Vector3(-13.6f, 2.05f, 11.25f), new Vector3(7.6f, 4.1f, 0.48f), wallMat, false);
            Box(p, new Vector3(13.6f, 2.05f, 11.25f), new Vector3(7.6f, 4.1f, 0.48f), wallMat, false);
            Box(p, new Vector3(0f, 0.58f, 11.25f), new Vector3(19.6f, 1.16f, 0.48f), wallMat, false);
            Box(p, new Vector3(0f, 3.82f, 11.25f), new Vector3(19.6f, 0.56f, 0.48f), wallMat, false);

            Box(p, new Vector3(0f, 1.18f, 11.25f), new Vector3(19.8f, 0.18f, 0.64f), frameMat, false);
            Box(p, new Vector3(0f, 3.54f, 11.25f), new Vector3(19.8f, 0.18f, 0.60f), frameMat, false);
            foreach (float wx in new[] { -9.7f, -3.2f, 3.2f, 9.7f })
                Box(p, new Vector3(wx, 2.36f, 11.25f), new Vector3(0.18f, 2.36f, 0.56f), frameMat, false);
            Box(p, new Vector3(0f, 2.36f, 11.25f), new Vector3(19.4f, 2.30f, 0.05f), ProceduralSurfaceTextures.GetGlassPane(), false, false);

            BuildKitchenExterior(p);

            // Orantili 2 adet dev celik tencere + ocak + kepce + kapak (karakterlerle uyumlu 2.3m genislik)
            foreach (float z in new[] { -5.4f, 5.4f })
            {
                Vector3 basePos = new Vector3(0f, 0f, z);
                Box(p, basePos + new Vector3(0f, 0.08f, 0f), new Vector3(2.85f, 0.16f, 2.85f), darkIron, false);
                Cyl(p, basePos + new Vector3(0f, 0.18f, 0f), new Vector3(2.45f, 0.04f, 2.45f), gasFlame, false);
                Cyl(p, basePos + new Vector3(0f, 0.85f, 0f), new Vector3(2.30f, 0.68f, 2.30f), steel, true);
                Cyl(p, basePos + new Vector3(0f, 1.52f, 0f), new Vector3(2.44f, 0.05f, 2.44f), steel, false);
                Cyl(p, basePos + new Vector3(0f, 1.46f, 0f), new Vector3(2.16f, 0.03f, 2.16f), soup, false);

                Sphere(p, basePos + new Vector3(-0.36f, 1.50f, 0.26f), new Vector3(0.25f, 0.10f, 0.25f), carrot);
                Sphere(p, basePos + new Vector3(0.42f, 1.50f, -0.20f), new Vector3(0.23f, 0.10f, 0.23f), carrot);
                Sphere(p, basePos + new Vector3(0.05f, 1.50f, 0.44f), new Vector3(0.21f, 0.08f, 0.21f), herb);

                foreach (float side in new[] { -1f, 1f })
                {
                    Box(p, basePos + new Vector3(side * 1.26f, 1.18f, 0f), new Vector3(0.28f, 0.10f, 0.52f), steel, false);
                    Box(p, basePos + new Vector3(side * 1.42f, 1.18f, 0f), new Vector3(0.14f, 0.14f, 0.64f), darkIron, false);
                }

                var ladle = Box(p, basePos + new Vector3(0.55f, 1.88f, 0.32f), new Vector3(0.14f, 1.45f, 0.14f), woodLadle, false);
                ladle.transform.localRotation = Quaternion.Euler(22f, 0f, -28f);

                var lid = Cyl(p, basePos + new Vector3(-1.38f, 0.74f, 0.88f), new Vector3(1.65f, 0.04f, 1.65f), steel, false);
                lid.transform.localRotation = Quaternion.Euler(68f, 35f, 0f);
                Cyl(lid.transform, new Vector3(0f, 2.2f, 0f), new Vector3(0.24f, 1.5f, 0.24f), darkIron, false);
            }

            // Bulasik sungerleri
            foreach (Vector3 sPos in new[] { new Vector3(-7.6f, 0f, -6.8f), new Vector3(7.6f, 0f, 6.8f) })
            {
                Box(p, sPos + new Vector3(0f, 0.26f, 0f), new Vector3(2.2f, 0.52f, 1.3f), ProceduralSurfaceTextures.GetSpongeYellow(), true);
                Box(p, sPos + new Vector3(0f, 0.58f, 0f), new Vector3(2.24f, 0.14f, 1.34f), ProceduralSurfaceTextures.GetSpongeGreen(), false);
            }

            // Retro pastel ekmek kizartma makinesi ve kizarmis ekmek dilimleri
            Vector3 tPos = new Vector3(-8.2f, 0f, 6.8f);
            Box(p, tPos + new Vector3(0f, 0.72f, 0f), new Vector3(2.1f, 1.44f, 1.35f), toasterTeal, true);
            Box(p, tPos + new Vector3(0f, 1.58f, -0.25f), new Vector3(1.45f, 0.75f, 0.22f), toastCrust, false);
            Box(p, tPos + new Vector3(0f, 1.58f, 0.25f), new Vector3(1.45f, 0.75f, 0.22f), toastCrust, false);

            // Tuzluk ve karabiberlik
            Cyl(p, new Vector3(8.5f, 0.80f, -6.8f), new Vector3(0.95f, 0.80f, 0.95f), ProceduralSurfaceTextures.GetSolid("Salt", Color.white, 0.7f), false);
            Sphere(p, new Vector3(8.5f, 1.62f, -6.8f), new Vector3(0.92f, 0.48f, 0.92f), steel);
        }

        private static void BuildKitchenExterior(Transform p)
        {
            Material grass = ProceduralSurfaceTextures.GetGrass();
            Material fence = ProceduralSurfaceTextures.GetSolid("Fence", new Color(0.98f, 0.96f, 0.92f), 0.3f);
            Material trunk = ProceduralSurfaceTextures.GetShipWood();
            Material leaves = ProceduralSurfaceTextures.GetSolid("Leaves", new Color(0.24f, 0.74f, 0.26f), 0.2f);
            Material houseWall = ProceduralSurfaceTextures.GetSolid("HouseWall", new Color(1f, 0.92f, 0.76f), 0.3f);
            Material roof = ProceduralSurfaceTextures.GetSolid("HouseRoof", new Color(0.90f, 0.32f, 0.22f), 0.4f);
            Material cloud = ProceduralSurfaceTextures.GetSolid("Cloud", Color.white, 0.1f);

            Box(p, new Vector3(0f, -0.4f, 30f), new Vector3(115f, 0.2f, 50f), grass, false, false);
            Box(p, new Vector3(0f, 0.8f, 16.5f), new Vector3(44f, 0.18f, 0.15f), fence, false, false);
            for (float fx = -20f; fx <= 20f; fx += 1.7f)
                Box(p, new Vector3(fx, 0.55f, 16.5f), new Vector3(0.24f, 1.5f, 0.18f), fence, false, false);

            foreach (float tx in new[] { -14f, -5.5f, 6.5f, 15f })
            {
                Cyl(p, new Vector3(tx, 1.4f, 22f), new Vector3(0.68f, 1.6f, 0.68f), trunk, false, false);
                Sphere(p, new Vector3(tx, 3.7f, 22f), new Vector3(3.6f, 3.0f, 3.6f), leaves, false);
            }

            foreach (float hx in new[] { -16f, 16f })
            {
                Box(p, new Vector3(hx, 2.5f, 32f), new Vector3(7.5f, 5.0f, 6.5f), houseWall, false, false);
                var r = Box(p, new Vector3(hx, 5.6f, 32f), new Vector3(8.2f, 1.7f, 7.0f), roof, false, false);
                r.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
            }

            foreach (Vector3 cp in new[] { new Vector3(-11f, 9.0f, 36f), new Vector3(2f, 10.2f, 38f), new Vector3(13f, 8.8f, 35f) })
            {
                Sphere(p, cp, new Vector3(4.8f, 1.7f, 2.4f), cloud, false);
                Sphere(p, cp + new Vector3(1.9f, 0.3f, 0f), new Vector3(3.4f, 1.5f, 2.2f), cloud, false);
            }
        }

                public static void BuildIceShip(Transform p)
        {
            Material ice = ProceduralSurfaceTextures.GetCrackedIce();
            Material deepIce = ProceduralSurfaceTextures.GetSolid("DeepIce", new Color(0.32f, 0.78f, 0.98f), 0.95f, 0.15f);
            Material wood = ProceduralSurfaceTextures.GetShipWood();
            Material sail = ProceduralSurfaceTextures.GetSolid("ShipSail", new Color(0.97f, 0.98f, 1f), 0.2f);
            Material buoyRed = ProceduralSurfaceTextures.GetSolid("BuoyRed", new Color(0.98f, 0.26f, 0.18f), 0.5f);
            Material hullDark = ProceduralSurfaceTextures.GetSolid("ShipHull", new Color(0.18f, 0.26f, 0.38f), 0.5f);

            // Dikdortgen oyun alaninin etrafinda alcak ahsap gemi korkuluklari
            foreach (float z in new[] { -11.25f, 11.25f })
            {
                Box(p, new Vector3(0f, 0.24f, z), new Vector3(34.6f, 0.48f, 0.45f), wood, false);
                Box(p, new Vector3(0f, 0.96f, z), new Vector3(34.6f, 0.15f, 0.24f), wood, false);
                for (float x = -15f; x <= 15f; x += 3.0f)
                    Box(p, new Vector3(x, 0.54f, z), new Vector3(0.20f, 0.88f, 0.20f), wood, false);
            }
            foreach (float x in new[] { -17.25f, 17.25f })
            {
                Box(p, new Vector3(x, 0.22f, 0f), new Vector3(0.45f, 0.44f, 22.8f), wood, false);
            }

            // Gemi govdesi dis kabugu (tamamen y = 0 guverte altinda, iceri tasmaz)
            Box(p, new Vector3(0f, -0.78f, 0f), new Vector3(35.2f, 1.35f, 23.2f), hullDark, false, false);

            // Sivri Pruva (sol burun - x = -17.35 disindan baslar, kalenin onune girmez)
            Box(p, new Vector3(-20.2f, -0.65f, 0f), new Vector3(5.8f, 1.2f, 14.0f), hullDark, false, false);
            Box(p, new Vector3(-24.2f, -0.55f, 0f), new Vector3(4.5f, 1.2f, 6.5f), hullDark, false, false);
            var bowRailL = Box(p, new Vector3(-21.8f, 0.35f, -6.2f), new Vector3(10.2f, 0.75f, 0.45f), wood, false, false);
            bowRailL.transform.localRotation = Quaternion.Euler(0f, 31f, 0f);
            var bowRailR = Box(p, new Vector3(-21.8f, 0.35f, 6.2f), new Vector3(10.2f, 0.75f, 0.45f), wood, false, false);
            bowRailR.transform.localRotation = Quaternion.Euler(0f, -31f, 0f);
            var bowsprit = Cyl(p, new Vector3(-27.8f, 1.25f, 0f), new Vector3(0.36f, 4.4f, 0.36f), wood, false, false);
            bowsprit.transform.localRotation = Quaternion.Euler(0f, 0f, 76f);

            // Sag tarafta kic guverte ve kaptan kosku (mavi kalenin arkasinda)
            Box(p, new Vector3(20.2f, -0.55f, 0f), new Vector3(5.6f, 1.2f, 21.0f), wood, false, false);
            Box(p, new Vector3(21.4f, 1.15f, 0f), new Vector3(2.8f, 1.8f, 8.2f), sail, false, false);
            Cyl(p, new Vector3(21.5f, 2.55f, 0f), new Vector3(0.95f, 1.1f, 0.95f), buoyRed, false, false);

            // Orantili kristal buzullar (oyun ici engeller)
            BuildIcebergCluster(p, new Vector3(-6.2f, 0f, 5.4f), ice, deepIce);
            BuildIcebergCluster(p, new Vector3(6.2f, 0f, -5.4f), ice, deepIce);

            foreach (float z in new[] { -6.8f, 6.8f })
            {
                Box(p, new Vector3(0f, 0.85f, z), new Vector3(2.4f, 1.7f, 1.35f), ice, true);
                var shard = Box(p, new Vector3(0.5f, 1.4f, z), new Vector3(1.05f, 1.3f, 0.95f), deepIce, false);
                shard.transform.localRotation = Quaternion.Euler(14f, 25f, -18f);
            }

            // Gemi direkleri ve yelkenler
            foreach (float z in new[] { -10.8f, 10.8f })
            {
                Cyl(p, new Vector3(-3.0f, 3.2f, z), new Vector3(0.40f, 3.2f, 0.40f), wood, false);
                Cyl(p, new Vector3(-3.0f, 4.1f, z), new Vector3(1.30f, 0.35f, 1.30f), wood, false);
                Box(p, new Vector3(-3.0f, 5.2f, z), new Vector3(4.8f, 0.25f, 0.25f), wood, false);
                Box(p, new Vector3(-3.0f, 4.55f, z - Mathf.Sign(z) * 0.14f), new Vector3(4.2f, 1.30f, 0.08f), sail, false);
            }

            // Can simitleri
            foreach (float x in new[] { -9.5f, 9.5f })
            {
                Cyl(p, new Vector3(x, 0.65f, -11.15f), new Vector3(1.05f, 0.12f, 1.05f), buoyRed, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Cyl(p, new Vector3(x, 0.65f, 11.15f), new Vector3(1.05f, 0.12f, 1.05f), buoyRed, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            // Etraftaki deniz, buz daglari ve uzak gemiler
            Box(p, new Vector3(0f, -1.15f, 0f), new Vector3(260f, 0.2f, 260f), ProceduralSurfaceTextures.GetOceanWater(), false, false);
            Vector3[] bergs = { new Vector3(-32f, -0.4f, 28f), new Vector3(34f, -0.4f, 30f), new Vector3(-36f, -0.4f, -29f), new Vector3(30f, -0.4f, -32f), new Vector3(0f, -0.4f, 40f) };
            for (int i = 0; i < bergs.Length; i++)
            {
                var b1 = Box(p, bergs[i], new Vector3(7.5f, 4.0f, 6.2f), ice, false, false);
                b1.transform.localRotation = Quaternion.Euler(8f, i * 37f, -10f);
            }

            BuildDistantShip(p, new Vector3(-34f, -0.6f, 18f), 25f, hullDark, wood, sail, buoyRed);
            BuildDistantShip(p, new Vector3(38f, -0.6f, -19f), -145f, hullDark, wood, sail, buoyRed);
            BuildDistantShip(p, new Vector3(8f, -0.6f, 44f), 85f, hullDark, wood, sail, buoyRed);
        }

        private static void BuildDistantShip(Transform p, Vector3 pos, float yaw, Material hull, Material wood, Material sail, Material red)
        {
            GameObject ship = new GameObject("DistantShip");
            ship.transform.SetParent(p, false);
            ship.transform.localPosition = pos;
            ship.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Box(ship.transform, new Vector3(0f, 0.4f, 0f), new Vector3(10.5f, 1.5f, 3.5f), hull, false, false);
            Box(ship.transform, new Vector3(2.4f, 1.5f, 0f), new Vector3(3.5f, 1.2f, 2.8f), sail, false, false);
            Cyl(ship.transform, new Vector3(2.6f, 2.5f, 0f), new Vector3(0.65f, 0.85f, 0.65f), red, false, false);
            Cyl(ship.transform, new Vector3(-1.6f, 2.7f, 0f), new Vector3(0.24f, 2.4f, 0.24f), wood, false, false);
            Box(ship.transform, new Vector3(-1.6f, 3.1f, 0f), new Vector3(0.12f, 2.1f, 3.0f), sail, false, false);
        }

        private static void BuildIcebergCluster(Transform p, Vector3 pos, Material ice, Material deepIce)
        {
            Cyl(p, pos + new Vector3(0f, 1.05f, 0f), new Vector3(1.85f, 1.05f, 1.85f), ice, true);
            var peak1 = Box(p, pos + new Vector3(-0.25f, 1.65f, 0.15f), new Vector3(1.05f, 1.55f, 1.05f), deepIce, false);
            peak1.transform.localRotation = Quaternion.Euler(12f, 32f, -15f);
            var peak2 = Box(p, pos + new Vector3(0.38f, 1.25f, -0.25f), new Vector3(0.95f, 1.15f, 0.95f), ice, false);
            peak2.transform.localRotation = Quaternion.Euler(-16f, 18f, 22f);
        }

        private static GameObject Box(Transform p, Vector3 pos, Vector3 sc, Material m, bool solid, bool castShadows = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = sc;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m;
            if (!castShadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (!solid) Object.Destroy(g.GetComponent<Collider>());
            return g;
        }

        private static GameObject Cyl(Transform p, Vector3 pos, Vector3 sc, Material m, bool solid, bool castShadows = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = sc;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m;
            if (!castShadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (!solid) Object.Destroy(g.GetComponent<Collider>());
            return g;
        }

        private static GameObject Sphere(Transform p, Vector3 pos, Vector3 sc, Material m, bool castShadows = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = sc;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m;
            if (!castShadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.Destroy(g.GetComponent<Collider>());
            return g;
        }
    }
}