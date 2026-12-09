using UnityEngine;
namespace PhotonVR.V3 {
    public sealed class WardrobeStation:MonoBehaviour {
        [SerializeField] private NetworkSession session;
        [SerializeField] private TextMesh display;
        [SerializeField] private GameObject[] previewModels;
        private int index;
        private string note="";
        private Wardrobe Local(){
            if(!session||!session.Runner||!session.Runner.IsRunning)return null;
            return session.Runner.TryGetPlayerObject(session.Runner.LocalPlayer,out var player)&&player?player.GetComponent<Wardrobe>():null;
        }
        public void Bind(NetworkSession value,TextMesh screen){session=value;display=screen;}
        public void Next(){Move(1);}
        public void Previous(){Move(-1);}
        private void Move(int delta){
            var w=Local();if(!w||w.Count==0)return;
            index=(index+delta+w.Count)%w.Count;note="";Refresh();
        }
        public void Equip(){
            var w=Local();note=w&&w.RequestToggle(index)?"Request sent":"Unavailable or locked";Refresh();
        }
        private void Update(){Refresh();}
        private void Refresh(){
            var w=Local();var item=w?w.ItemAt(index):null;
            if(display)display.text=item==null?"WARDROBE\nNo items / join a room":"WARDROBE\n"+item.displayName+" / "+item.slot+"\n"+(w.IsEquipped(index)?"EQUIPPED":w.CanEquip(index)?"AVAILABLE":"LOCKED")+"\n"+note;
            if(previewModels!=null)for(int i=0;i<previewModels.Length;i++)if(previewModels[i]&&previewModels[i]!=gameObject){
                bool active=item!=null&&i==index;if(previewModels[i].activeSelf!=active)previewModels[i].SetActive(active);
            }
        }
    }
}
