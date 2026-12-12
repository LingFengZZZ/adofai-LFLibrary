using System;
using System.Collections.Generic;
using System.Linq;
using LFLibrary;

class ModelTests
{
    static int checks;
    static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    static List<LevelRecord> Query(List<LevelRecord> rows, string text, LibrarySource source, LibrarySort sort)
    {
        return Query(rows, text, source, sort, 0, 10);
    }
    static List<LevelRecord> Query(List<LevelRecord> rows, string text, LibrarySource source, LibrarySort sort, int min, int max)
    {
        return LibraryModel.Query(rows, text, source, sort, k => k == "1", k => k == "3" ? "练习 变速" : "", k => k == "2" ? 30 : 0, min, max);
    }
    static int Main()
    {
        try
        {
            var rows = new List<LevelRecord> {
                new LevelRecord { Key="1", Title="A", Artist="Xi", Author="测试", Difficulty=10, IsWorkshop=true, SearchText="a xi 测试" },
                new LevelRecord { Key="2", Title="B", Artist="Y", Author="作者", Difficulty=2, IsWorkshop=false, SearchText="b y 作者" },
                new LevelRecord { Key="3", Title="C", Artist="Xi", Author="另一人", Difficulty=7, IsWorkshop=true, SearchText="c xi 另一人" }
            };
            Check(Query(rows,"",LibrarySource.Workshop,LibrarySort.Title).Count==2,"Workshop filter");
            Check(Query(rows,"",LibrarySource.Local,LibrarySort.Title).Single().Key=="2","Local filter");
            Check(Query(rows,"",LibrarySource.Favorites,LibrarySort.Title).Single().Key=="1","Favorite filter");
            Check(Query(rows,"Xi 测试",LibrarySource.All,LibrarySort.Title).Single().Key=="1","AND case-insensitive search");
            Check(Query(rows,"练习",LibrarySource.All,LibrarySort.Title).Single().Key=="3","User tag search");
            Check(Query(rows,"不存在",LibrarySource.All,LibrarySort.Title).Count==0,"Empty result");
            Check(Query(rows,"",LibrarySource.All,LibrarySort.Difficulty).Select(r=>r.Key).SequenceEqual(new[]{"1","3","2"}),"Difficulty sort");
            Check(Query(rows,"",LibrarySource.All,LibrarySort.Recent).First().Key=="2","Recent sort");
            Check(Query(rows,"",LibrarySource.All,LibrarySort.Title,0,10).Count==3,"Widest difficulty range keeps every level");
            Check(Query(rows,"",LibrarySource.All,LibrarySort.Title,3,8).Single().Key=="3","Difficulty band keeps only levels inside it");
            Check(Query(rows,"",LibrarySource.All,LibrarySort.Title,5,6).Count==0,"Empty difficulty band returns nothing");
            var unrated = new List<LevelRecord> { new LevelRecord { Key="9", Title="F", Difficulty=0, SearchText="f" } };
            Check(Query(unrated,"",LibrarySource.All,LibrarySort.Title,0,10).Count==1,"Unrated level is visible in the widest range");
            Check(Query(unrated,"",LibrarySource.All,LibrarySort.Title,1,10).Count==0,"Unrated level drops out of a rated range");
            Check(LevelStats.MarginFromDifficulty(0)==LevelStats.MarginLenient,"Lenient difficulty maps to a lenient clear");
            Check(LevelStats.MarginFromDifficulty(1)==LevelStats.MarginNormal,"Normal difficulty maps to a normal clear");
            Check(LevelStats.MarginFromDifficulty(2)==LevelStats.MarginStrict,"Strict difficulty maps to a strict clear");
            Check(LevelStats.MarginFromDifficulty(9)==LevelStats.MarginNone,"Unknown difficulty has no judgement");
            Check(LevelStats.BetterJudgement(LevelStats.MarginLenient, LevelStats.MarginStrict)==LevelStats.MarginStrict,"Best judgement keeps the strictest clear");
            Check(LevelStats.BetterJudgement(LevelStats.MarginStrict, LevelStats.MarginLenient)==LevelStats.MarginStrict,"Worse runs cannot lower the best judgement");
            Check(LevelStats.BetterAccuracy(0.975f, 0.96f)==0.975f,"Best accuracy only moves up");
            Check(LevelStats.JudgeKey(LevelStats.MarginStrict)=="judgeStrict" && LevelStats.JudgeKey(0)=="judgeNone","Judgement keys");
            Check(LevelStats.FormatAccuracy(0f)=="\u2014","Missing accuracy shows a dash");
            Check(LevelStats.FormatAccuracy(0.995f)=="99.50%","Accuracy is shown as a percentage");
            Check(LibraryModel.Plain("<color=red>标题</color>")=="标题","Rich tags");
            Check(LibraryModel.DescriptionText("梅须逊雪三分白，雪却输梅一段香")=="梅须逊雪三分白，雪却输梅一段香", "Chinese workshop description preserved");
            Check(LibraryModel.DescriptionText("<中文简介>")=="<中文简介>", "Angle-bracket Chinese prose is not markup");
            Check(LibraryModel.DescriptionText("1 < 2 > 0")=="1 < 2 > 0", "Comparison text is preserved");
            Check(LibraryModel.DescriptionText("<b>中文</b><BR/>English<br />한국어<br>日本語")=="中文\nEnglish\n한국어\n日本語", "Formatted multilingual line breaks");
            Check(LibraryModel.DescriptionText("<color=#aabbcc><size=24>中文介绍</size></color>")=="中文介绍", "Style markup stripped without losing CJK text");
            Check(LibraryModel.DescriptionText("<#AABBCC>中文</color>")=="中文", "TMP short color markup stripped");
            Check(LibraryModel.DescriptionText("<link=\"level\">中文链接</link>")=="中文链接", "Link label preserved");
            Check(LibraryModel.DescriptionText("<p>首段</p><p>次段</p>")=="首段\n次段", "Paragraph boundaries preserved");
            Check(LibraryModel.DescriptionText("\uFEFF\0中文\r\n第二行\r第三行\u2028第四行\u2029末行\t注")=="中文\n第二行\n第三行\n第四行\n末行\t注", "Invisible controls removed and Unicode newlines normalized");
            Check(LibraryModel.DescriptionText("\n\n\n中文简介\n\n")=="中文简介", "Leading blank lines cannot hide description");
            Check(LibraryModel.DescriptionText("中文🙂 English")=="中文🙂 English", "Surrogate pairs survive text normalization");
            Check(LibraryModel.DescriptionText(null)=="" && LibraryModel.DescriptionText("  \n  ")=="", "Empty descriptions normalized");
            Check(LibraryModel.ChooseDescription("该谱面暂无简介。", "这是实际的中文简介", true, false, 1)=="这是实际的中文简介", "Nonempty index placeholder cannot hide Chinese file description");
            Check(LibraryModel.ChooseDescription("No description provided.", "中文正文", true, false, 2)=="中文正文", "English index placeholder cannot hide Chinese file description");
            Check(LibraryModel.ChooseDescription("旧的索引简介", "文件中的新简介", true, false, 1)=="文件中的新简介", "Actual file description overrides stale nonempty index");
            Check(LibraryModel.ChooseDescription("已有中文简介", null, false, false, 1)=="已有中文简介", "Useful index text stays visible during async file read");
            Check(LibraryModel.ChooseDescription("无简介", null, false, false, 1)==Localization.Text(1,"descriptionLoading"), "Placeholder shows pending state until file read completes");
            Check(LibraryModel.ChooseDescription("无简介", "", true, true, 1)==Localization.Text(1,"descriptionReadError"), "Placeholder and failed file lookup are not reported as no-description");
            Check(LibraryModel.ChooseDescription("已有中文简介", "", true, true, 1)=="已有中文简介", "Read failure retains real indexed description");
            Check(LibraryModel.ChooseDescription("无简介", "", true, false, 1)==Localization.Text(1,"noDescription"), "Only completed empty sources produce no-description");
            string diskFailureChinese = "硬盘驱动器出现了故障！它的内存正被抹去！逃离这场由“M1n3c4rt”和“CyanAqua”这两种病毒一一策划的曲折试炼，它们只有一个目的：毁掉你这一整天！";
            Check(LibraryModel.ChooseDescription("", " ", true, false, 1, diskFailureChinese)==diskFailureChinese, "Disk Failure: localized description wins when levelDesc is one blank space");
            Check(LibraryModel.ChooseDescription("无简介", null, false, false, 1, diskFailureChinese)==diskFailureChinese, "Localized text does not wait for file loading");
            Check(LibraryModel.ChooseDescription("索引旧文", "文件正文", true, false, 1, "<color=white>本地化正文</color>")=="本地化正文", "Native localization takes precedence and strips formatting");
            Check(LibraryModel.ChooseDescription("", "中文文件简介", true, false, 1, " ")=="中文文件简介", "Empty native translation retains file fallback");
            Check(LibraryModel.ChooseDescription("已有索引简介", null, true, true, 1, null)=="已有索引简介", "Missing native translation retains indexed fallback");
            var longDescription = string.Join("\n", Enumerable.Repeat("中文说明 English 한국어 日本語", 200).ToArray());
            Check(LibraryModel.DescriptionText(longDescription)==longDescription, "Long multilingual description is not truncated in model");
            Check(Enumerable.Range(1,4).All(language => Localization.Text(language,"noDescription")!="noDescription"), "No-description message localized in four languages");
            Check(LibraryModel.DifficultyRichText(1).Contains("#"),"Difficulty rich text");
            Check(LibraryModel.DifficultyColorHex(0).StartsWith("48D8"),"Difficulty green stop");
            Check(LibraryModel.DifficultyColorHex(1).StartsWith("A879"),"Difficulty purple stop");
            Check(LibraryModel.Columns(800,true)==3 && LibraryModel.Columns(200,true)==1 && LibraryModel.Columns(800,false)==1,"Columns");
            int first,last;
            LibraryModel.VisibleRange(10000,3,206,40000,650,out first,out last);
            Check(first>=0 && last<=10000 && last-first<30,"10000 items bounded visible pool");
            LibraryModel.VisibleRange(0,1,88,0,650,out first,out last);
            Check(first==0 && last==0,"Empty library");
            LibraryModel.VisibleRange(4,3,206,100000,650,out first,out last);
            Check(first==4 && last==4,"Stale scroll clamped");
            Check(LibraryModel.SafeAssetPath(@"C:\levels\1","../secret.txt")==null,"Path traversal rejected");
            Check(LibraryModel.SafeAssetPath(@"C:\levels\1",@"C:\secret.txt")==null,"Absolute asset rejected");
            Check(LibraryModel.SafeAssetPath(@"C:\levels\1",@"art\icon.png")==@"C:\levels\1\art\icon.png","Relative asset resolved");
            Check(CarouselMotion.Bound(-4, 9)==0 && CarouselMotion.Bound(99, 9)==8,"Carousel clamps at both ends");
            Check(CarouselMotion.Bound(5, 0)==0,"Empty carousel index is safe");
            var motion=new CarouselMotion(); motion.Reset(4,10); motion.Wheel(1,10);
            Check(motion.Target==5 && motion.Moving,"Wheel moves one target slot smoothly");
            float prior=motion.Position;
            bool advanced=false;
            for(int i=0;i<240;i++)
            {
                motion.Advance(1f/60f);
                Check(motion.Position+0.0001f>=prior,"Carousel damping does not reverse direction");
                if(motion.Position>4f) advanced=true;
                prior=motion.Position;
            }
            Check(advanced && !motion.Moving && motion.Position==5f,"Carousel damping settles exactly on center");
            motion.Wheel(30,10); Check(motion.Target==9,"Fast wheel input clamps at last level");
            motion.Wheel(-30,10); Check(motion.Target==1,"Fast reverse wheel input clamps each burst");
            motion.Wheel(-30,10); Check(motion.Target==0,"Reverse wheel input clamps at first level");
            motion.Reset(0,10); motion.Wheel(.35f,10); motion.Wheel(.35f,10); motion.Wheel(.35f,10);
            Check(motion.Target==1,"Fractional wheel input accumulates into one smooth slot");
            Check(ReferenceLayout.First(0, 0)==0 && ReferenceLayout.First(2, 3)==0, "Short libraries start at the first slot");
            Check(ReferenceLayout.First(0, 205)==0 && ReferenceLayout.First(204, 205)==201, "Four-card window reaches both ends");
            Check(ReferenceLayout.First(9.5f, 205)==8.5f, "Damped position maps continuously to the four-card window");
            Check(ReferenceLayout.Opacity(-1)==0 && ReferenceLayout.Opacity(4)==0 && ReferenceLayout.Opacity(1)==1, "Transitional cards fade at both ends");
            Check(Localization.Credit(1, "mapper", "谱面作者") == "谱师：谱面作者" &&
                Localization.Credit(2, "composer", "Music artist") == "Artist: Music artist" &&
                Localization.Credit(1, "composer", " ") == "曲师：—", "Chart credits retain roles and handle absent names");
            Func<string, float> measureLine = text => new System.Globalization.StringInfo(text).LengthInTextElements;
            Check(CardTextLayout.SingleLine("  Long\r\n title\t ") == "Long title", "Card text normalizes embedded line breaks");
            Check(CardTextLayout.Title("Short name", 12, measureLine) == "Short name", "Short titles stay on one line");
            Check(CardTextLayout.Title("Long title with words", 10, measureLine) == "Long title\nwith words", "Long titles break at word boundaries");
            Check(CardTextLayout.Title("多语言长谱名测试", 4, measureLine) == "多语言长\n谱名测试", "CJK titles use both lines without needless truncation");
            Check(CardTextLayout.Title("多语言长谱名测试版", 4, measureLine) == "多语言长\n谱名测…", "Long CJK titles wrap and end with ellipsis");
            Check(CardTextLayout.Ellipsize("谱师：甲、乙、张三李四", 8, measureLine, true) == "谱师：甲、乙…", "Credit truncation retains complete names");
            Check(CardTextLayout.Ellipsize("Mapper: Alice & Bobbbbb & Carol", 16, measureLine, true) == "Mapper: Alice…", "Credit truncation stops at a complete listed name");
            Check(CardTextLayout.Ellipsize("A😀e\u0301long", 4, measureLine, false) == "A😀e\u0301…", "Ellipsis preserves surrogate pairs and combining marks");
            Check(CardTextLayout.Ellipsize("Name", 0, measureLine, true) == "", "Empty layout width draws no text");
            foreach (var image in new[] { new[] { 128f, 128f }, new[] { 320f, 100f }, new[] { 63f, 260f } })
            {
                float scale = ReferenceLayout.IconScale(200, image[0], image[1]);
                Check(Math.Abs((image[0] + image[1]) * scale - 130) < .01f, "Image fits the diamond without distorting aspect");
            }
            Check(ReferenceLayout.TextWidth(387, 184, 121, 10) >= 140, "Grid leaves room for three text rows");
            float previousY = 0;
            for (int slot = 0; slot < ReferenceLayout.SlotCount; slot++)
            {
                float x, y, width, height, badge;
                ReferenceLayout.Card(slot, out x, out y, out width, out height, out badge);
                Check(y > previousY && x + width < ReferenceLayout.Width / 2 && y + height < ReferenceLayout.Height,
                    "Reference card fits the left side and follows slot order");
                Check(badge > height && ReferenceLayout.TextWidth(width, height, badge, 15) >= 235,
                    "Reference slot leaves room for the diamond and three text rows");
                previousY = y;
            }
            foreach (var screen in new[] { new[] { 1920f, 1080f }, new[] { 1280f, 1024f }, new[] { 3440f, 1440f } })
            {
                float scale = ReferenceLayout.Scale(screen[0], screen[1]);
                Check(ReferenceLayout.Width * scale <= screen[0] + .01f && ReferenceLayout.Height * scale <= screen[1] + .01f,
                    "Reference stage keeps both axes within the canvas");
            }
            var big=new List<LevelRecord>();
            for(int i=0;i<10000;i++) big.Add(new LevelRecord{Key=i.ToString(),Title=i.ToString(),SearchText="song artist author",Artist="artist",Author="author"});
            var watch=System.Diagnostics.Stopwatch.StartNew();
            var results=Query(big,"song artist",LibrarySource.All,LibrarySort.Title);
            Check(results.Count==10000,"Large library search");
            Console.WriteLine("PASS: "+checks+" checks; 10,000 item filter/sort "+watch.ElapsedMilliseconds+" ms");
            return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
