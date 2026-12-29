using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Vaultbreakers.Tests.EditMode
{
    public sealed class ArtImportTests
    {
        [TestCase("Idle")]
        [TestCase("Move")]
        public void LocomotionKeepsThePlayerUpright(string clipName)
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Vaultbreakers/Prefabs/Player/PF_Vaultbreaker_POC.prefab");
            var instance=Object.Instantiate(source);
            try
            {
                var facingRoot=instance.GetComponent<Vaultbreakers.Equipment.ModularAvatar>().ModelRoot;
                var model=instance.GetComponentInChildren<Animator>().gameObject;
                var bones=model.GetComponentsInChildren<Transform>(true);
                var hips=bones.Single(t=>t.name=="Hips");
                var neck=bones.Single(t=>t.name=="Neck");
                var clip=AssetDatabase.LoadAllAssetsAtPath("Assets/Vaultbreakers/Art/Animation/Vaultbreaker_Animations.fbx")
                    .OfType<AnimationClip>().Single(c=>c.name==clipName);
                for(var frame=0;frame<=24;frame++)
                {
                    clip.SampleAnimation(model,clip.length*frame/24f);
                    // PlayerFacing owns this pivot. Turning must never replace the FBX's axis conversion.
                    foreach(var yaw in new[]{0f,90f,180f,270f})
                    {
                        facingRoot.rotation=Quaternion.Euler(0,yaw,0);
                        var tilt=Vector3.Angle(Vector3.up,neck.position-hips.position);
                        Assert.That(tilt,Is.LessThan(12f),$"{clipName} frame {frame}, yaw {yaw}: hips {hips.position}, neck {neck.position}");
                    }
                }
            }
            finally {Object.DestroyImmediate(instance);}
        }

        [Test] public void AllTenAuthoredClipsImportAndKeepTranslationInGameplay()
        {
            var clips=AssetDatabase.LoadAllAssetsAtPath("Assets/Vaultbreakers/Art/Animation/Vaultbreaker_Animations.fbx").OfType<AnimationClip>().ToArray();
            foreach(var name in new[]{"Idle","Move","Melee","Ranged","Shield","ShieldHit","ShieldBreak","Dodge","Hit","Death"})
            {
                var clip=clips.FirstOrDefault(c=>c.name==name);Assert.That(clip,Is.Not.Null,name);
                Assert.That(clip.length,Is.GreaterThan(.05f),name);
            }
            foreach(var path in new[]{"Assets/Vaultbreakers/Prefabs/Player/PF_Vaultbreaker_POC.prefab","Assets/Vaultbreakers/Prefabs/Enemies/PF_Grunt.prefab","Assets/Vaultbreakers/Prefabs/Enemies/PF_Shooter.prefab","Assets/Vaultbreakers/Prefabs/Enemies/PF_Bruiser.prefab"})
            {
                var animator=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<Animator>(true);
                Assert.That(animator,Is.Not.Null,path);Assert.That(animator.applyRootMotion,Is.False,path);Assert.That(animator.runtimeAnimatorController,Is.Not.Null,path);
            }
        }
        [Test] public void UpperBodyMaskKeepsLocomotionBonesIndependent()
        {
            var mask=AssetDatabase.LoadAssetAtPath<AvatarMask>("Assets/Vaultbreakers/Art/Animation/UpperBody.mask");
            Assert.That(mask,Is.Not.Null);var upper=0;var legs=0;
            for(var i=0;i<mask.transformCount;i++)
            {
                var path=mask.GetTransformPath(i);
                if(path.EndsWith("Chest") || path.EndsWith("Hand_L")){Assert.That(mask.GetTransformActive(i),Is.True,path);upper++;}
                if(path.EndsWith("Hips") || path.Contains("UpperLeg")){Assert.That(mask.GetTransformActive(i),Is.False,path);legs++;}
            }
            Assert.That(upper,Is.GreaterThan(0));Assert.That(legs,Is.GreaterThan(0));
        }
        [Test] public void EveryClipKeepsSocketLocalBindingsAndPlayerRootFixed()
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Vaultbreakers/Prefabs/Player/PF_Vaultbreaker_POC.prefab");
            var instance=Object.Instantiate(source);
            try
            {
                var model=instance.GetComponentInChildren<Animator>().gameObject;
                var sockets=model.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("SOCKET_") || t.name.StartsWith("ANCHOR_")).ToArray();
                var positions=sockets.Select(t=>t.localPosition).ToArray();
                foreach(var clip in AssetDatabase.LoadAllAssetsAtPath("Assets/Vaultbreakers/Art/Animation/Vaultbreaker_Animations.fbx").OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")))
                    foreach(var fraction in new[]{0f,.5f,1f})
                    {
                        clip.SampleAnimation(model,clip.length*fraction);
                        for(var i=0;i<sockets.Length;i++)Assert.That(Vector3.Distance(sockets[i].localPosition,positions[i]),Is.LessThan(.0001f),clip.name+" / "+sockets[i].name);
                        Assert.That(instance.transform.position,Is.EqualTo(Vector3.zero));
                    }
            }
            finally {Object.DestroyImmediate(instance);}
        }
        [Test] public void DungeonCrateCollidersMatchTheVisibleCrates()
        {
            var scene=EditorSceneManager.OpenScene("Assets/Vaultbreakers/Scenes/Prototype/Dock9_Dungeon.unity",OpenSceneMode.Additive);
            try
            {
                var roots=scene.GetRootGameObjects();
                var crates=roots.SelectMany(r=>r.GetComponentsInChildren<BoxCollider>(true)).Where(c=>c.name=="Crate collision").ToArray();
                Assert.That(crates.Length,Is.EqualTo(9),"Three crates per room.");
                // The steel lid (0.90-0.98m) spans the crate; the height band excludes neighbouring lamp hoods.
                var lids=new List<Vector3>();
                foreach(var filter in roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).Where(f=>f.name.StartsWith("Zone_") && f.name.EndsWith("Steel")))
                    using(var data=MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh))
                    using(var points=new NativeArray<Vector3>(data[0].vertexCount,Allocator.Temp))
                    {
                        data[0].GetVertices(points);
                        lids.AddRange(points.Select(p=>filter.transform.TransformPoint(p)).Where(p=>p.y>.88f && p.y<.965f));
                    }
                foreach(var crate in crates)
                {
                    var centre=crate.transform.TransformPoint(crate.center);var half=Vector3.Scale(crate.size,crate.transform.lossyScale)*.5f;
                    var lid=lids.Where(p=>Mathf.Abs(p.x-centre.x)<half.x+.05f && Mathf.Abs(p.z-centre.z)<half.z+.05f).ToArray();
                    Assert.That(lid,Is.Not.Empty,"No visible crate at the collider "+centre);
                    Assert.That(lid.Max(p=>p.x)-lid.Min(p=>p.x),Is.EqualTo(half.x*2).Within(.1f),"Crate width at "+centre);
                    Assert.That(lid.Max(p=>p.z)-lid.Min(p=>p.z),Is.EqualTo(half.z*2).Within(.1f),"Crate depth at "+centre);
                }
            }
            finally {EditorSceneManager.CloseScene(scene,true);}
        }
        [Test] public void RebuiltAssetsHaveFiniteGeometryAndConsistentImportSettings()
        {
            var paths=new[]{"Characters/Enemies/Enemy_Grunt","Characters/Enemies/Enemy_Shooter","Characters/Enemies/Enemy_Bruiser","Environments/Combat_Arena","Environments/Dock9_Dungeon","Environments/Training_Target","Environments/Showcase_Deck","VFX/Enemy_Bolt","VFX/Player_Bolt"};
            foreach(var suffix in paths)
            {
                var path="Assets/Vaultbreakers/Art/"+suffix+".fbx";
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);Assert.That(importer,Is.Not.Null,path);
                Assert.That(importer.globalScale,Is.EqualTo(1));Assert.That(importer.addCollider,Is.False);
                var root=AssetDatabase.LoadAssetAtPath<GameObject>(path);var meshes=root.GetComponentsInChildren<MeshFilter>(true);
                Assert.That(meshes.Length,Is.GreaterThan(0));
                foreach(var filter in meshes){Assert.That(filter.sharedMesh,Is.Not.Null);Assert.That(float.IsNaN(filter.sharedMesh.bounds.size.sqrMagnitude),Is.False);Assert.That(filter.sharedMesh.vertexCount,Is.GreaterThan(0));}
            }
        }
    }
}
