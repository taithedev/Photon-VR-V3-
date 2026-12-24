using UnityEngine;
namespace PhotonVR.V3 {
    [RequireComponent(typeof(NetworkTrigger))]
    public sealed class NetworkTriggerVisual:MonoBehaviour {
        [SerializeField] private Renderer indicator;
        [SerializeField] private Color inactive=new Color(.2f,.25f,.3f);
        [SerializeField] private Color active=new Color(.15f,1f,.6f);
        private NetworkTrigger trigger;
        private MaterialPropertyBlock properties;
        private bool applied,previous;
        private void Awake(){trigger=GetComponent<NetworkTrigger>();}
        private void OnEnable(){applied=false;}
        public void Bind(Renderer target){indicator=target;}
        private void LateUpdate(){
            if(!trigger||!trigger.Ready||!indicator)return;
            bool state=trigger.IsActive;if(applied&&state==previous)return;
            applied=true;previous=state;
            if(properties==null)properties=new MaterialPropertyBlock();
            indicator.GetPropertyBlock(properties);
            properties.SetColor("_Color",state?active:inactive);
            properties.SetColor("_BaseColor",state?active:inactive);
            indicator.SetPropertyBlock(properties);
        }
    }
}
