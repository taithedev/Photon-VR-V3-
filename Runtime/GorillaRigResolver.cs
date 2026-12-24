using System;
using System.Collections.Generic;
using System.Reflection;
using Fusion;
using UnityEngine;
namespace PhotonVR.V3 {
    // Optional read-only adapter for the public GorillaLocomotion.Player field layout.
    // No GorillaLocomotion/Unity XR package reference, movement scripts or SDK code are bundled.
    public static class GorillaRigResolver {
        public const string GorillaType="GorillaLocomotion.Player";
        public const string XROriginType="Unity.XR.CoreUtils.XROrigin";
        public static bool IsNonNetworkAnchor(Transform t)=>t&&!t.GetComponentInParent<NetworkObject>(true);
        public static bool IsLocalAnchor(Transform t)=>IsNonNetworkAnchor(t)&&t.gameObject.activeInHierarchy;
        private static bool Within(Transform item,Transform root)=>!root||item==root||item.IsChildOf(root);
        private static bool IsKnown(MonoBehaviour c,string name){
            if(!c||!c.isActiveAndEnabled||!IsLocalAnchor(c.transform))return false;
            for(Type type=c.GetType();type!=null;type=type.BaseType)if(type.FullName==name)return true;
            return false;
        }
        private static Transform ToTransform(object value){
            if(value is Component component&&component)return component.transform;
            if(value is GameObject go&&go)return go.transform;
            return null;
        }
        private static Transform ReadAnchor(MonoBehaviour source,params string[] names){
            if(!source)return null;
            var type=source.GetType();
            foreach(var name in names){
                try{
                    const BindingFlags flags=BindingFlags.Public|BindingFlags.Instance;
                    var field=type.GetField(name,flags);
                    object value=field!=null?field.GetValue(source):null;
                    if(field==null){
                        var prop=type.GetProperty(name,flags);
                        if(prop!=null&&prop.CanRead&&prop.GetIndexParameters().Length==0)value=prop.GetValue(source);
                    }
                    var anchor=ToTransform(value);
                    if(IsLocalAnchor(anchor))return anchor;
                }catch(Exception){/* Optional adapters may have different public layouts. */}
            }
            return null;
        }
        private static Transform UniqueCamera(Transform root){
            if(!IsLocalAnchor(root))return null;
            Camera single=null,main=null;int count=0,mainCount=0;
            foreach(var camera in root.GetComponentsInChildren<Camera>(false)){
                if(!camera||!camera.isActiveAndEnabled||!IsLocalAnchor(camera.transform))continue;
                single=camera;count++;
                if(camera.CompareTag("MainCamera")){main=camera;mainCount++;}
            }
            if(mainCount==1)return main.transform;
            return count==1?single.transform:null;
        }
        private static string Key(string name)=>name.Replace(" ","").Replace("-","").Replace("_","").ToLowerInvariant();
        private static Transform Named(Transform root,params string[] names){
            if(!IsLocalAnchor(root))return null;
            var all=root.GetComponentsInChildren<Transform>(false);
            foreach(var name in names){
                Transform one=null;int count=0;
                foreach(var t in all)if(t!=root&&IsLocalAnchor(t)&&Key(t.name)==Key(name)){one=t;count++;}
                if(count==1)return one;
                if(count>1)return null; // never guess between equally named controllers.
            }
            return null;
        }
        public static string Bind(LocalVRRig rig,MonoBehaviour[] candidates){
            if(!rig||!IsLocalAnchor(rig.transform))return "Select a local, non-networked tracking rig.";
            var root=rig.LocomotionRoot;
            var source=rig.LocomotionSource;
            if(source&&(!source.isActiveAndEnabled||!IsLocalAnchor(source.transform)||!Within(source.transform,root)))
                return "Explicit locomotion source is inactive, outside the selected root or networked.";
            if(root&&!IsLocalAnchor(root))return "Selected rig root is inactive or networked.";
            if(!source){
                var matching=new List<MonoBehaviour>();
                foreach(var c in candidates??Array.Empty<MonoBehaviour>())if(IsKnown(c,GorillaType)&&Within(c.transform,root))matching.Add(c);
                if(matching.Count>1)return "Multiple Gorilla Locomotion players found. Assign the local source explicitly.";
                if(matching.Count==1)source=matching[0];
                else{
                    foreach(var c in candidates??Array.Empty<MonoBehaviour>())if(IsKnown(c,XROriginType)&&Within(c.transform,root))matching.Add(c);
                    if(matching.Count>1)return "Multiple XR Origins found. Assign the local root.";
                    if(matching.Count==1)source=matching[0];
                }
            }
            if(!root&&source)root=source.transform;
            if(!root)return rig.HasRequiredAnchors?"Manual rig ready.":"No local Gorilla Locomotion player or XR Origin found. Assign a source/root or drag anchors.";
            int assigned=0;
            var headCollider=ReadAnchor(source,"headCollider");
            Transform head=UniqueCamera(headCollider)??ReadAnchor(source,"Camera","headCamera")??UniqueCamera(root)??headCollider??
                ReadAnchor(source,"headFollower","head")??Named(root,"Main Camera","Head","HMD");
            Transform body=ReadAnchor(source,"bodyCollider","body")??Named(root,"Body","BodyCollider");
            Transform left=rig.UseCollisionFollowingHands?ReadAnchor(source,"leftHandFollower","leftFollower","leftHandTransform","leftController"):
                ReadAnchor(source,"leftHandTransform","leftController","leftHandController","leftHandFollower","leftFollower");
            Transform right=rig.UseCollisionFollowingHands?ReadAnchor(source,"rightHandFollower","rightFollower","rightHandTransform","rightController"):
                ReadAnchor(source,"rightHandTransform","rightController","rightHandController","rightHandFollower","rightFollower");
            left=left??Named(root,"LeftHandController","LeftController","LeftHand");
            right=right??Named(root,"RightHandController","RightController","RightHand");
            // Fill only empty or destroyed slots. Do not modify tracking, physics or avatar objects.
            if(!rig.head&&IsLocalAnchor(head)){rig.head=head;assigned++;}
            if(!rig.leftHand&&IsLocalAnchor(left)&&left!=rig.head&&left!=rig.rightHand){rig.leftHand=left;assigned++;}
            if(!rig.rightHand&&IsLocalAnchor(right)&&right!=rig.head&&right!=rig.leftHand){rig.rightHand=right;assigned++;}
            if(!rig.body&&IsLocalAnchor(body)&&body!=rig.head&&body!=rig.leftHand&&body!=rig.rightHand){rig.body=body;assigned++;}
            return (rig.HasRequiredAnchors?"Rig ready. ":"Required camera/hand anchors are missing or ambiguous. ")+
                "Bound "+assigned+" empty slots from "+(source?source.GetType().Name:root.name)+".";
        }
    }
}
