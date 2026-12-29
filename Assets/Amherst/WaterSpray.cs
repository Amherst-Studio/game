using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // WaterKick owns the visual contact for both local and nearby characters.
        void WaterSpray(Vector2 point, float level, Vector2 direction, float force, bool sound = true)
        {
            if (!Valley.Headless && sound && force > 0)
                townAudio?.Swim21Step(point.x, point.y, Mathf.Lerp(-11f, -5f, force));
        }
    }

    public sealed partial class Neighborhood
    {
        ParticleSystem waterFan, waterReturn;
        Transform waterPlane;

        // Shared setup for world-space emissions. Unity owns particle motion and lifetime.
        ParticleSystem WaterEmitter(string label, Transform parent, int capacity, bool surface)
        {
            var go = new GameObject(label);
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.maxParticles = capacity;
            main.startSpeed = 0;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = waterInk;
            renderer.sortingOrder = surface ? 1 : 2;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var props = new MaterialPropertyBlock();
            props.SetVector("_CameraFadeParams", new Vector4(.03f, 8, 0, 0));
            if (surface)
            {
                renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                props.SetTexture("_BaseMap", waterFlecks);
                main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
                // Pick a small patch from the river material's existing foam mask.
                var sheet = ps.textureSheetAnimation;
                sheet.enabled = true;
                sheet.numTilesX = sheet.numTilesY = 4;
                sheet.startFrame = new ParticleSystem.MinMaxCurve(0, 1);
                sheet.frameOverTime = 0;
            }
            renderer.SetPropertyBlock(props);
            var fade = ps.colorOverLifetime;
            var gradient = new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(.15f,0),new GradientAlphaKey(1,.09f),
                      new GradientAlphaKey(.72f,.47f),new GradientAlphaKey(0,1)});
            fade.enabled = true;
            fade.color = gradient;
            return ps;
        }

        void MakeWaterFan()
        {
            waterPlane = new GameObject("Local waterline").transform;
            waterPlane.SetParent(transform, false);
            waterFan = WaterEmitter("Breaking water", transform, 384, false);
            var main = waterFan.main;
            main.gravityModifier = 1;
            main.startLifetime = .68f;
            main.startSize = new ParticleSystem.MinMaxCurve(.006f,.021f);
            var shape = waterFan.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = .047f;
            shape.angle = 37;
            shape.scale = new Vector3(1.55f,.38f,1);
            var look = waterFan.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Stretch;
            look.velocityScale = .006f;
            look.lengthScale = 1.12f;
            look.trailMaterial = waterInk;
            var trail = waterFan.trails;
            trail.enabled = true;
            trail.ratio = .36f;
            trail.lifetime = .115f;
            trail.minVertexDistance = .009f;
            trail.worldSpace = true;
            trail.dieWithParticles = true;
            trail.widthOverTrail = new ParticleSystem.MinMaxCurve(1.07f,AnimationCurve.Linear(0,.37f,1,1));
            var size = waterFan.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1.4f, AnimationCurve.EaseInOut(0,1,.54f,.35f));

            // The streamed surface isn't a PhysX collider. A horizontal collision plane
            // at the current contact is enough for these short, local arcs.
            var hit = waterFan.collision;
            hit.enabled = true;
            hit.type = ParticleSystemCollisionType.Planes;
            hit.AddPlane(waterPlane);
            hit.lifetimeLoss = 1;
            hit.bounce = 0;
            hit.radiusScale = .25f;

            waterReturn = WaterEmitter("Re-entry bubbles", waterFan.transform, 384, true);
            var bubbles = waterReturn.main;
            bubbles.loop = false;
            bubbles.startLifetime = new ParticleSystem.MinMaxCurve(.18f,.46f);
            bubbles.startSize = new ParticleSystem.MinMaxCurve(.04f,.084f);
            var burst = waterReturn.emission;
            burst.enabled = true;
            burst.rateOverTime = 0;
            burst.SetBursts(new[]{new ParticleSystem.Burst(0,1)});
            var children = waterFan.subEmitters;
            children.enabled = true;
            children.AddSubEmitter(waterReturn, ParticleSystemSubEmitterType.Collision,
                ParticleSystemSubEmitterProperties.InheritColor);
            waterReturn.gameObject.SetActive(true);
            waterFan.gameObject.SetActive(true);
            waterFan.Play(false);
        }

        void KickSpray(Vector2 at, Vector2 direction, float force)
        {
            if (force <= 0 || FoamCell(waterField, at) < 0 || !EnsureWaterFoam()) return;
            if (!waterFan) MakeWaterFan();
            float y = WaterY(at);
            if (Mathf.Abs(waterPlane.position.y - y) > .18f) waterFan.Clear(true);
            var point = new Vector3(at.x, y, -at.y);
            waterPlane.position = point;
            var along = direction.sqrMagnitude > .001f ?
                new Vector3(direction.x,0,-direction.y).normalized : Vector3.forward;
            var across = Vector3.Cross(Vector3.up, along);
            var main = waterFan.main;
            float speed = Mathf.Lerp(.35f,2.34f,force);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed*.52f,speed*1.21f);
            main.startColor = WaterLight(.55f);
            for (int side = -1; side <= 1; side += 2)
            {
                var axis = Vector3.up + across*(side*.65f) + along*(.32f+.32f*FoamRand());
                waterFan.transform.SetPositionAndRotation(point+Vector3.up*.022f+across*(side*.068f),
                    Quaternion.LookRotation(axis, across*side));
                waterFan.Emit(Mathf.RoundToInt(6+force*22));
            }
        }
    }
}
