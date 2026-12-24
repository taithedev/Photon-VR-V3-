using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
namespace PhotonVR.V3.Editor {
    [Serializable] public sealed class PublishedRelease {
        public string tag_name,target_commitish;
        public bool draft,prerelease;
        public PublishedAsset[] assets;
    }
    [Serializable] public sealed class PublishedAsset {
        public string name,digest;
        public long size;
    }
    public static class PackageUpdatePolicy {
        public const string PackageName="com.photonvr.v3";
        public const string Repository="https://github.com/taithedev/Photon-VR-V3-.git";
        public const string Api="https://api.github.com/repos/taithedev/Photon-VR-V3-";
        public const string Web="https://github.com/taithedev/Photon-VR-V3-";
        public const int MaxArchiveBytes=10*1024*1024;
        private static readonly Regex VersionPattern=new Regex(@"^v?(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})(?:-preview\.([1-9][0-9]{0,4}))?\z",RegexOptions.CultureInvariant);
        private static bool Parse(string value,out int[] version){
            version=null;if(string.IsNullOrEmpty(value)||value.Length>40)return false;
            var m=VersionPattern.Match(value);if(!m.Success)return false;
            version=new[]{int.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture),int.Parse(m.Groups[2].Value,CultureInfo.InvariantCulture),int.Parse(m.Groups[3].Value,CultureInfo.InvariantCulture),m.Groups[4].Success?int.Parse(m.Groups[4].Value,CultureInfo.InvariantCulture):int.MaxValue};
            return true;
        }
        public static bool IsVersion(string value)=>Parse(value,out _);
        public static bool IsCommit(string value)=>value!=null&&Regex.IsMatch(value,@"\A[0-9a-fA-F]{40}\z",RegexOptions.CultureInvariant);
        public static bool IsNewer(string candidate,string current){
            if(!Parse(candidate,out var a)||!Parse(current,out var b))return false;
            for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return a[i]>b[i];
            return false;
        }
        public static PublishedRelease Select(PublishedRelease[] releases,string current,bool allowPreview){
            if(!Parse(current,out _)||releases==null)return null;
            PublishedRelease best=null;
            foreach(var release in releases){
                if(release==null||release.draft||release.tag_name==null||!release.tag_name.StartsWith("v",StringComparison.Ordinal)||
                   !Parse(release.tag_name,out var version)||release.prerelease!=(version[3]!=int.MaxValue)||(!allowPreview&&release.prerelease)||
                   !IsCommit(release.target_commitish)||!IsNewer(release.tag_name,current))continue;
                if(best==null||IsNewer(release.tag_name,best.tag_name))best=release;
            }
            return best;
        }
        public static bool IsOfficialGitDependency(string manifest){
            if(string.IsNullOrEmpty(manifest)||manifest.Length>1024*1024)return false;
            // Match exactly the package's single JSON string entry; reject escaped or duplicate values.
            var matches=Regex.Matches(manifest,"\\\"com\\.photonvr\\.v3\\\"\\s*:\\s*\\\"([^\\\"\\\\\\r\\n]+)\\\"");
            if(matches.Count!=1)return false;
            var value=matches[0].Groups[1].Value;
            if(value==Repository)return true;
            if(!value.StartsWith(Repository+"#",StringComparison.Ordinal))return false;
            string pin=value.Substring(Repository.Length+1);
            return IsCommit(pin)||(pin.StartsWith("v",StringComparison.Ordinal)&&IsVersion(pin));
        }
        public static bool VerifiedRef(PublishedRelease release,string type,string sha)=>release!=null&&type=="commit"&&IsCommit(sha)&&IsCommit(release.target_commitish)&&string.Equals(sha,release.target_commitish,StringComparison.OrdinalIgnoreCase);
        public static bool VerifiedManifest(PublishedRelease release,string name,string version)=>release!=null&&name==PackageName&&release.tag_name=="v"+version&&IsVersion(version);
        public static string CommitUrl(string commit){
            if(!IsCommit(commit))throw new ArgumentException("Invalid commit.");
            return Repository+"#"+commit.ToLowerInvariant();
        }
        public static PublishedAsset Archive(PublishedRelease release){
            if(release?.assets==null||!IsVersion(release.tag_name))return null;
            string name="Photon-VR-V3-"+release.tag_name.Substring(1)+".unitypackage";
            var matches=release.assets.Where(a=>a!=null&&a.name==name).ToArray();
            if(matches.Length!=1)return null;
            var asset=matches[0];
            return asset.size>0&&asset.size<=MaxArchiveBytes&&asset.digest!=null&&Regex.IsMatch(asset.digest,@"\Asha256:[0-9a-fA-F]{64}\z")?asset:null;
        }
        public static bool VerifyArchive(PublishedAsset asset,byte[] bytes){
            if(asset==null||bytes==null||bytes.LongLength!=asset.size||bytes.Length>MaxArchiveBytes)return false;
            using(var sha=SHA256.Create()){
                string digest="sha256:"+BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
                return string.Equals(asset.digest,digest,StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
