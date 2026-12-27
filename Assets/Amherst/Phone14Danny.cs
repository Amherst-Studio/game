using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // The shipped contact keeps its id even when the display name or dialogue changes.
        const int Danny14 = -2;
        bool IsDanny14 => string.Equals(friend14?.id, "highlander", System.StringComparison.OrdinalIgnoreCase)
                          && body14.name == "highlander" && friend14.drives.driver == -1;
        static readonly Vector3 Sill14 = new Vector3(-.84f, 1.145f, .204f);

        // Sculpt on a private copy of the short-sleeved MetaHuman. Never edit the
        // player's meshes, outfit or library, including when both rigs are visible.
        Mesh dannyFace14, dannyHair14;
        void DressDanny14(CastRig rig){
            rig.body.name = "Danny";
            var tint = new MaterialPropertyBlock();
            // The local wardrobe has the matching jeans on the same MetaHuman skeleton.
            var wardrobe = People20Traveler(0);
            SkinnedMeshRenderer jeans = null;
            if(wardrobe != people20.source.hero.prefab){
                foreach(var part in wardrobe.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if(part.name.EndsWith("_trousers", System.StringComparison.Ordinal)) jeans = part;
            }
            foreach(var skin in rig.body.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                if(jeans && skin.name == jeans.name){
                    skin.sharedMesh = jeans.sharedMesh;
                    skin.sharedMaterial = jeans.sharedMaterial;
                }
                var materials = skin.sharedMaterials;
                for(int i = 0; i < materials.Length; i++){
                    Color32 colour;
                    switch(materials[i].name){
                        case "coat": colour = new Color32(29, 39, 65, 255); break;
                        case "trousers": colour = new Color32(96, 140, 178, 255); break;
                        case "hair": colour = new Color32(89, 92, 103, 255); break;
                        case "hairbrows": colour = new Color32(152, 144, 143, 255); break;
                        default: continue;
                    }
                    tint.SetColor("_BaseColor", colour);
                    skin.SetPropertyBlock(tint, i);
                }
                if(skin == rig.person.skin) dannyFace14 = Profile14(skin, false);
                else if(skin.name.EndsWith("_hair", System.StringComparison.Ordinal)) dannyHair14 = Profile14(skin, true);
            }
        }

        static Mesh Profile14(SkinnedMeshRenderer skin, bool hair){
            var mesh = Instantiate(skin.sharedMesh);
            mesh.name = hair ? "Danny hair" : "Danny face";
            var points = mesh.vertices;
            // Bind pose in metres. The FBX's mesh axes differ from the seated skeleton.
            var toBody = Matrix4x4.TRS(skin.transform.localPosition, skin.transform.localRotation, skin.transform.localScale);
            var toMesh = toBody.inverse;
            for(int i = 0; i < points.Length; i++){
                Vector3 p = toBody.MultiplyPoint3x4(points[i]);
                float y = p.y, z = p.z, x = Mathf.Abs(p.x);
                if(hair){
                    // Tight sides, lifted forelock swept back from the brow.
                    float front = Mathf.SmoothStep(0, 1, (z - .033f) / .091f);
                    float lift = front * Mathf.SmoothStep(0, 1, (y - 1.765f) / .067f);
                    p.x *= 1 - .055f * Mathf.InverseLerp(1.75f, 1.8f, y);
                    p.y += .035f * lift;
                    p.z -= .013f * lift;
                }else{
                    // Soften the angle of the jaw, fill the cheeks and shape the
                    // bridge, tip and chin without moving the eye or neck seams.
                    float jaw = Mathf.Clamp01(1 - Mathf.Abs(y - 1.641f) / .065f);
                    float cheek = Mathf.Clamp01(1 - Mathf.Abs(y - 1.704f) / .034f);
                    float nose = Mathf.Clamp01(1 - Mathf.Abs(y - 1.708f) / .038f)
                               * Mathf.InverseLerp(.027f, .005f, x) * Mathf.InverseLerp(.118f, .15f, z);
                    p.x *= 1 + (.085f * jaw + .077f * cheek) * Mathf.InverseLerp(.014f, .075f, z);
                    p.z += .004f * nose + .006f * jaw * Mathf.InverseLerp(.083f, .138f, z)
                         + .004f * cheek * Mathf.InverseLerp(.02f, .045f, x) * Mathf.InverseLerp(.04f, .1f, z);
                    p.y += .009f * Mathf.InverseLerp(1.66f, 1.61f, y) * Mathf.InverseLerp(.08f, .12f, z);
                }
                points[i] = toMesh.MultiplyPoint3x4(p);
            }
            mesh.vertices = points;
            mesh.RecalculateBounds();
            skin.sharedMesh = mesh;
            return mesh;
        }

        static void RestOnSill14(BodySide arm, in Matrix4x4 pose){
            var hand = arm.wrist;
            var fingers = arm.digits;
            var palm = Quaternion.LookRotation(fingers[2,0].position - hand.position,
                                               fingers[1,0].position - fingers[4,0].position);
            var aim = pose.rotation * Quaternion.LookRotation(new Vector3(-.33f, -.085f, 1), Vector3.right);
            var relaxed = aim * Quaternion.Inverse(palm) * hand.rotation;
            Reach(arm.upper, arm.lower, hand, pose.MultiplyPoint3x4(Sill14),
                  pose.MultiplyVector(new Vector3(-1, .07f, -.2f)));
            hand.rotation = relaxed;
            // The seated clip leaves the thumb hanging through the inner lip of
            // the door. Rest it alongside the palm, above the weather strip.
            var thumb = fingers[0,0];
            var alongSill = pose.MultiplyVector(new Vector3(.34f, .12f, 1));
            thumb.rotation = Quaternion.FromToRotation(fingers[0,2].position - thumb.position, alongSill) * thumb.rotation;
        }
    }
}
