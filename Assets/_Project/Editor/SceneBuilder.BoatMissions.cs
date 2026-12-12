using EyesOnTheLight.Boat;
using EyesOnTheLight.Flow;
using UnityEngine;

namespace EyesOnTheLight.EditorTools
{
    public static partial class SceneBuilder
    {
        private static void ConfigureBoatHullMask(Transform boat, Palette palette)
        {
            // CreateEnvironment gives the imported lake this scene name before building the boat.
            var lake = GameObject.Find("Water (" + WaterModels[1] + ")");
            if (lake == null) throw new System.InvalidOperationException("S1 hull masking requires the storm lake.");
            var mask = boat.gameObject.AddComponent<HullWaterMask>();
            mask.boat = boat.Find("Rocking Hull"); mask.water = lake.GetComponentsInChildren<Renderer>();
            var water = Material("S1 Hull Masked Water", "EyesOnTheLight/BoatMaskedWater", Color.white);
            water.CopyPropertiesFromMaterial(palette.lowPoly);
            foreach (var renderer in mask.water) renderer.sharedMaterial = water;
            mask.Apply();
        }

        private static void ConfigureBoatReveal(GameObject target, Palette palette)
        {
            var fade = target.GetComponent<BeaconFade>();
            if (fade != null) Object.DestroyImmediate(fade);
            var column = Find(target.transform, "Cream Light Column");
            if (column != null) Object.DestroyImmediate(column.gameObject);
            var figure = Find(target.transform, "Jesus (glowing low-poly figure)");
            var visual = target.AddComponent<BoatLightReveal>();
            visual.figure = figure.GetComponentsInChildren<Renderer>();
            var figureMaterial = Material("S1 Revealed Figure", "EyesOnTheLight/BoatRevealFigure", new Color(1.4f, 1.4f, 1.4f, 0f));
            foreach (var renderer in visual.figure) renderer.sharedMaterial = figureMaterial;
            var halo = Find(target.transform, "Soft Cream Halo");
            halo.localScale = new Vector3(3f, 3f, 1f);
            var core = Find(target.transform, "Bright Cream Core");
            core.localScale = new Vector3(0.8f, 0.8f, 1f);
            visual.glow = new[] { halo.GetComponent<Renderer>(), core.GetComponent<Renderer>() };
            visual.pointLight = target.GetComponentInChildren<Light>();
            visual.Apply(0f, 0f);
        }
    }
}
