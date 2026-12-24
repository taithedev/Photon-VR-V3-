using System.Text;
namespace PhotonVR.V3 {
    public static class AvatarNamePolicy {
        public const int MaxLength = 24;
        // Display labels only; not authenticated identifiers or staff badges.
        public static string Normalize(string input) {
            var builder=new StringBuilder(MaxLength);
            foreach(char c in input??"") {
                if(builder.Length>=MaxLength) break;
                if((c>='a'&&c<='z')||(c>='A'&&c<='Z')||(c>='0'&&c<='9')||c=='-'||c=='_'||c==' ') {
                    if(c==' '&&(builder.Length==0||builder[builder.Length-1]==' '))continue;
                    builder.Append(c);
                }
            }
            string label=builder.ToString().Trim();
            return label.Length==0?"Player":label;
        }
    }
}
