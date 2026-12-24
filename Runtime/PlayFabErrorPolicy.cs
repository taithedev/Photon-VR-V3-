namespace PhotonVR.V3 {
    public static class PlayFabErrorPolicy {
        public static string Safe(string method,long code,string error){
            string safe="";
            if(!string.IsNullOrEmpty(error)&&error.Length<=80){
                bool valid=true;foreach(char c in error)if(!(c>='a'&&c<='z')&&!(c>='A'&&c<='Z')&&!(c>='0'&&c<='9')&&c!='_'){valid=false;break;}
                if(valid)safe=" / "+error;
            }
            string detail=method=="LoginWithAndroidDeviceID"||method=="LoginWithCustomID"?
                " New player creation may be restricted by this PlayFab title; use an authorized account or verified server login.":"";
            return "PlayFab "+method+" failed (HTTP "+code+safe+")."+detail;
        }
    }
}
