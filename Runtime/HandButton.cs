using UnityEngine;
using UnityEngine.Events;
namespace PhotonVR.V3 {
    [RequireComponent(typeof(Collider))]
    public sealed class HandButton:MonoBehaviour {
        public string acceptedTag="FC";
        public HandSide side=HandSide.Either;
        public bool allowLegacyUnityTag;
        [Min(.05f)]public float debounce=.25f;
        public UnityEvent pressed=new UnityEvent();
        private float next;
        private void Reset(){GetComponent<Collider>().isTrigger=true;}
        private void OnTriggerEnter(Collider other){
            if(Time.unscaledTime<next||!HandTag.Matches(other,acceptedTag,side,allowLegacyUnityTag))return;
            next=Time.unscaledTime+debounce;pressed.Invoke();
        }
        public void Press(){if(Time.unscaledTime<next)return;next=Time.unscaledTime+debounce;pressed.Invoke();}
    }
}
