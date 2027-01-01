using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace CartoonRacer
{
    // All comparison, save and automation keys stay in the original language.
    // The presentation forms are for the legacy UGUI Text generator, which does no shaping.
    public sealed class RacerLabel : Text
    {
        const string Preference = "cr_arabic";
        static bool? active;
        static Font arabicFont;
        static Dictionary<string,string> entries;
        static Dictionary<char,List<string>> phrases;
        static readonly Regex Tags = new Regex(@"</?(?:size|color|i|b)(?:=[^>]*)?>", RegexOptions.IgnoreCase);
        static readonly Regex Space = new Regex(@"[ \t]+");
        static readonly Regex Runs = new Regex(@"[a-zA-Z0-9]+(?:[.,:/_\-][a-zA-Z0-9]+)*%?");
        static readonly Regex Arabic = new Regex(@"[\u0621-\u064A]");
        static readonly Regex Latin = new Regex(@"[A-Za-z]");
        static readonly Regex Filename = new Regex(@"Racer-\d+-\d+-\d+\.png");
        static readonly Regex Suffix = new Regex(@"(?<=\d)(?:st|nd|rd|th)\b");
        static readonly Regex Units = new Regex(@"(?<=\d) *(m|s)\b");
        static readonly char[] QuadBrackets = { '(', ')', '[', ']', '{', '}' };
        // Base Arabic letter followed by its isolated presentation form. Consecutive
        // presentation forms encode final, initial and medial joins in that order.
        const string Forms = "ءﺀآﺁأﺃؤﺅإﺇئﺉاﺍبﺏةﺓتﺕثﺙجﺝحﺡخﺥدﺩذﺫرﺭزﺯسﺱشﺵصﺹضﺽطﻁظﻅعﻉغﻍفﻑقﻕكﻙلﻝمﻡنﻥهﻩوﻭىﻯيﻱ";
        const string Stops = "ءآأؤإاةدذرزوى";
        string localized;
        Font original;
        UIVertex[] quad;
        bool initialized;

        internal static bool Enabled => active ??= PlayerPrefs.GetInt(Preference,0)==1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLanguage() { active=null; arabicFont=null; }

        internal static void Choose(bool value, bool persist=true)
        {
            active=value;
            if(persist) { PlayerPrefs.SetInt(Preference,value?1:0); PlayerPrefs.Save(); }
            foreach(var t in Resources.FindObjectsOfTypeAll<RacerLabel>())
                if(t && t.gameObject.scene.IsValid()) t.RefreshLanguage();
        }

        public override string text
        {
            get => base.text;
            set
            {
                if(initialized && base.text==value) return;
                base.text=value;
                RefreshLanguage();
            }
        }
        void RefreshLanguage()
        {
            initialized=true;
            string raw=base.text;
            bool switcher=raw=="Language";
            localized=switcher ? (Enabled?null:"العربية") : Enabled ? Translate(raw) : null;
            if (switcher && Enabled) localized="English";
            if (!string.IsNullOrEmpty(localized))
            {
                if(!original) original=font;
                if(!arabicFont) arabicFont=Resources.Load<Font>("UI/Fonts/RacerArabic");
                if(arabicFont) font=arabicFont;
            }
            else if(original) { font=original; original=null; }
            SetVerticesDirty();
        }

        static void LoadWords()
        {
            if(entries!=null) return;
            entries=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            phrases=new Dictionary<char,List<string>>();
            foreach(string line in Resources.Load<TextAsset>("UI/Arabic").text.Split('\n'))
            {
                int i=line.IndexOf('=');
                if(i<=0) continue;
                var key=line.Substring(0,i);
                entries[key]=line.Substring(i+1).Trim();
                char first=char.ToLowerInvariant(key[0]);
                if(!phrases.TryGetValue(first,out var row)) phrases[first]=row=new List<string>();
                row.Add(key);
            }
            foreach(var row in phrases.Values) row.Sort((x,y)=>y.Length.CompareTo(x.Length));
        }

        internal static string Translate(string source)
        {
            if(string.IsNullOrEmpty(source) || !Latin.IsMatch(source)) return null;
            LoadWords();
            if(entries.TryGetValue(source,out var direct)) return direct;
            string s=Space.Replace(Tags.Replace(source,"")," ").Trim();
            if (entries.TryGetValue(s,out direct)) return direct;
            if(s.Length==0 || s=="s" || s=="m") return null;
            if(s.StartsWith("Finish ",StringComparison.Ordinal) && s.EndsWith(" without a respawn.",StringComparison.Ordinal))
                s="Complete "+s.Substring(7);
            if(s.Contains(" h ") || s.EndsWith(" left") || s.StartsWith("Done. Next one"))
                s=s.Replace(" h "," س ").Replace(" m "," د ").Replace(" m"," د");
            s=Suffix.Replace(s,"");
            s=Units.Replace(s,m=>m.Groups[1].Value=="s"?" ث":" م");
            var text=new StringBuilder();
            for(int i=0;i<s.Length;)
            {
                string found=null;
                if (s[i]=='R' && s.IndexOf("Racer-",i,StringComparison.Ordinal)==i)
                {
                    var file=Filename.Match(s,i);
                    if(file.Success && file.Index==i) { text.Append(file.Value); i+=file.Length; continue; }
                }
                if((i==0 || !char.IsLetter(s[i-1])) && phrases.TryGetValue(char.ToLowerInvariant(s[i]),out var row))
                {
                    foreach(var key in row)
                    {
                        int end=i+key.Length;
                        if(end>s.Length || end<s.Length && char.IsLetter(s[end])) continue;
                        if(string.Compare(s,i,key,0,key.Length,StringComparison.OrdinalIgnoreCase)==0)
                        { found=key; break; }
                    }
                }
                if(found==null) text.Append(s[i++]);
                else
                {
                    text.Append(found=="On" && s[i]=='o' && i>0 ? "في" : entries[found]);
                    i+=found.Length;
                }
            }
            string result=text.ToString();
            return Arabic.IsMatch(result)?result:null;
        }

        static bool Joined(char before,char after)
            => Forms.IndexOf(before)>=0 && Stops.IndexOf(before)<0 && after!='ء' &&
               (Forms.IndexOf(after)>=0 || after>='\uFEF5' && after<='\uFEFB');

        internal static string Visual(string line)
        {
            if(!Arabic.IsMatch(line)) return line;
            line=line.Replace("لا","ﻻ").Replace("لأ","ﻷ").Replace("لإ","ﻹ").Replace("لآ","ﻵ");
            char[] result=new char[line.Length];
            for(int i=0;i<line.Length;i++)
            {
                char c=line[i];
                int index=Forms.IndexOf(c);
                bool previous=i>0 && Joined(line[i-1],c);
                if(index>=0 && (index&1)==0)
                    c=(char)(Forms[index+1]+(previous?1:0)+(i+1<line.Length && Joined(c,line[i+1])?2:0));
                else if(c>='\uFEF5' && c<='\uFEFB' && previous) c++;
                else
                {
                    int j=Array.IndexOf(QuadBrackets,c);
                    if(j>=0) c=QuadBrackets[j^1];
                }
                result[line.Length-1-i]=c;
            }
            // Preserve clocks, addresses, keyboard keys and numeric fractions.
            foreach(Match m in Runs.Matches(line)) Array.Reverse(result,line.Length-m.Index-m.Length,m.Length);
            return new string(result);
        }

        static string Lines(string value, int max)
        {
            var output=new StringBuilder();
            foreach(string raw in value.Split('\n'))
            {
                string rest=raw;
                while(rest.Length>max)
                {
                    int split=rest.LastIndexOf(' ',max);
                    if(split<1) break;
                    output.Append(Visual(rest.Substring(0,split))).Append('\n');
                    rest=rest.Substring(split+1);
                }
                output.Append(Visual(rest)).Append('\n');
            }
            return output.ToString().TrimEnd('\n');
        }

        protected override void OnPopulateMesh(VertexHelper target)
        {
            if(localized==null || !font) { base.OnPopulateMesh(target); return; }
            target.Clear();
            if(localized.Length==0) return;
            var rect=rectTransform.rect;
            var settings=GetGenerationSettings(rect.size);
            // Break at word boundaries before visual ordering. Fit the complete run, never trim a join.
            settings.horizontalOverflow=HorizontalWrapMode.Overflow;
            settings.verticalOverflow=VerticalWrapMode.Overflow;
            settings.resizeTextForBestFit=false;
            settings.richText=false;
            int anchor=(int)alignment;
            // Keep headlines clear of the image, back arrow and vehicle tabs.
            bool fixedColumn=fontSize>=38 || text=="Graphics";
            settings.textAnchor=fixedColumn ? alignment : (TextAnchor)(anchor-anchor%3+2-anchor%3);
            int limit=rect.height>=fontSize*2.1f && rect.width>0
                ? Mathf.Max(12,Mathf.FloorToInt(rect.width*1.85f/fontSize)) : int.MaxValue;
            m_DisableFontTextureRebuiltCallback=true;
            try
            {
                var gen=cachedTextGenerator;
                gen.Populate(Lines(localized,limit),settings);
                // A dynamic font atlas update can rebuild another label during Populate.
                // All UGUI graphics share this helper, so clear any nested label now.
                target.Clear();
                var list=gen.verts;
                if(list.Count==0) return;
                float unit=1/pixelsPerUnit;
                var bounds=new Bounds(list[0].position*unit,Vector3.zero);
                for(int i=1;i<list.Count;i++) bounds.Encapsulate(list[i].position*unit);
                float scale=1;
                if(rect.width>8) scale=Mathf.Min(scale,rect.width/Mathf.Max(1,bounds.size.x));
                if(rect.height>8) scale=Mathf.Min(scale,rect.height/Mathf.Max(1,bounds.size.y));
                Vector3 center=rect.center;
                center.x+=(fixedColumn?-1:1)*(1-anchor%3)*Mathf.Max(0,rect.width-bounds.size.x*scale)*.5f;
                center.y+=(1-anchor/3)*Mathf.Max(0,rect.height-bounds.size.y*scale)*.5f;
                quad??=new UIVertex[4];
                for(int i=0;i<list.Count;i++)
                {
                    var vertex=list[i];
                    vertex.position=center+(vertex.position*unit-bounds.center)*scale;
                    quad[i%4]=vertex;
                    if(i%4==3) target.AddUIVertexQuad(quad);
                }
            }
            finally {m_DisableFontTextureRebuiltCallback=false;}
        }
    }
}
