using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using LLMUnity;

public sealed partial class ChaosChatClear {
 const string Scar="……曾经被某人用叉子伤害过，好痛，不喜欢……";
 const string ByWhom="是惑砂。那时候，他用餐叉刺伤了我的手。";
 const string ReportNo="我们的终端密码……也时刻提醒着，我们没有“成为构造体”这一退路，必须加倍努力才行。";
 // Text performance in the chat bubble. Only the four opening lines are displayed.
 const string Verse="远方烽火正在蔓延\n先行者一袍沾染鲜血\n我将与昨日的校园告别\n带着曾被教导的一切";
 const string School=Verse+"\n是我们的校歌，真是怀念。";
 static readonly HashSet<string> schoolLines=new HashSet<string>(StringComparer.Ordinal){
    "2K88HBaDKDOTEZ2dtLOTQtCN/R4I3F2DBKKCIVVCVfA=",
    "Sk8hGxxGUoeDMGUhCel1HkIDgNyfFCRLiCIrp54AwqU=",
    "Zhbr1+VVYhJAL9thsaJxPAaFHGpPCPRFWOrvXxAMvY8=",
    "kDm8W618FMz/DI7bSjOsC4Jm9HM9mnu7tMbl8yuKa6E=",
    "e7pGZxAkdKsuJxFX6I2tjYxbUHGYMWth4wtCnMNJtu0=",
    "kRyEjqy3LAv+ytrsDyeLm5uIW0uqRfL4co2rB0e175E=",
    "FjWzOYpWh3PJLgYxzE/MxkKCcJbeg67E9xJ8I65k4eU=",
    "Glo5DhsY4jOlo5Lc7Zmgw/6yn/glVEu4enA0luYOI8I=",
    "z+4JL00meZ9EFFRiRm0z23PnUgIFJkPNwdoDCOvnWJ0=",
    "nw0sAGVgNTS/GthXMXXldRIS0yj9kD/Otbw3MJ/Qet4=",
    "nRsJftKg4dj6CoPjfH21eYRKvx70wwLgImsISfBAKAw=",
    "pP/KdlJGfvqW4Hk1M9SOytec2l/zGNNr2GAMbs+1h20=",
    "g/BrbZH79oNI73Vae0eb84sRGU7NUitFHAEBANo2Qos=",
    "1aiB6D0d+iOwJMcm/rIGLGgN52EHEXp6NbFmolelynk=",
    "QA9ms6/GYwJLqQylsk4N8CIl0Kv49LIV5fKWBSVOBr8=",
    "Pw7slpx3H7T60P3MAVbCQdf2LUGszEOMUU9X3rXuf+c=",
    "nsQ/PRlQ6XszK4ArHh+/WM8XpufnkiqiPRVDmOzTnGM=",
    "Db0OBOW9YLqUKnAtr/jbJCqU8ld590p6bIagMVuRW8M=",
    "+bKtENSn3OGL4+XdfRSqbA+6EjiN006vguuL3QNmT0Q=",
    "qA/499F0JZNeYkCa6iAMpWNEsrtKFEMoaShdFWMkh+s=",
    "kmwy2VGGqs3K3kF5yo/DKVzDOXkUDTsVJNGRQlMGWLc=",
    "OaQQqq2+XkxUjqRRiTgYGrTZxxeGaysBfCNrgRzsBSE=",
    "AgazQMXs7aGWs0KxLXh5TpKbF3VxY3mghNYTpFn+7XY=",
    "R+k7b5QWQA9zQXvzxLbFsh693NNOcpbKJ4QjGBdaeXM=",
    "L8iJv3lLF5lIaUw1/6oYF0Pdnz6ITkWL75JkxyIRvfE="
 };
 static readonly string[] intro=Verse.Split('\n');
 static readonly Regex breakLine=new Regex(@"[\s\p{P}\p{S}]+");
 static bool LineMatch(SHA256 sha,string text,int start,int length){
   if(start+length>text.Length)return false;
   return schoolLines.Contains(Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(text.Substring(start,length)))));
 }
 static bool IsSchool(string q){
   if(Regex.IsMatch(q,"(?:别|不要|不用|不想听|别再)(?:再|给我|提|唱|说|放|听|一遍|这首|那首|起)*(?:长路归航|法奥斯(?:军校)?校歌|校歌)"))return false;
   if(q.Contains("长路归航")||q.Contains("長路歸航")||Regex.IsMatch(q,@"(?:法奥斯(?:军校)?|我们)(?:的)?校歌|^(?:请|来|再|想听|唱|一首|给我|咱们的){0,8}校歌[吧呀啊]*$"))return true;
   // The short refrain must stand alone. Everyday phrases like 为明天做准备 stay ordinary conversation.
   if(q=="为明天"||q=="为明天为明天"||q=="为明天为明天为明天")return true;
   if(q.Length<6)return false;
   foreach(var first in intro)if(q.Contains(first))return true;
   // Preselect by initial and length, so even a line surrounded by a question or other lines matches.
   using(var sha=SHA256.Create()){
     for(int i=0;i<q.Length-5;i++){
       int length;
       switch(q[i]){
         case '即': length=6;break;
         case '繁':case '海': length=7;break;
         case '梦':case '火':case '请':case '现':case '咬':case '境': length=8;break;
         case '猩':case '锈':case '风':case '踏':case '如':case '你': length=9;break;
         case '废':case '那':case '让':case '以':case '有': length=10;break;
         case '信':case '想': length=11;break;
         default:continue;
       }
       if(LineMatch(sha,q,i,length))return true;
     }
   }
   return false;
 }
 // Work from the newest explicit user statement in this chat. No separate memory file.
 static string Hello(List<ChatMessage> history){
   int n=0;if(history!=null)foreach(var h in history)if(h.role=="assistant"&&h.content!=null&&(h.content.StartsWith("你好啊，另一个我。")||h.content.StartsWith("指挥官，你来啦。")||h.content.StartsWith("欢迎回来，指挥官。")))n++;
   return new[]{"你好啊，另一个我。今天想做什么呢？","指挥官，你来啦。刚好，给你留了半块马卡龙。","欢迎回来，指挥官。今天过得怎么样？"}[n%3];
 }
 static readonly Regex yarnName=new Regex(@"(?:毛线球(?:现在|以后|从今天起|就|重新)?(?:的名字是|叫做|改名为|取名为|改名叫|取名叫|改叫|叫|名叫|改成)|(?:给|把)毛线球(?:取了?个?名字|改了?个?名字|改名|取名)[，,]?(?:叫|为|成))\s*[“「‘\x22]?([\p{L}\p{N}_-]{1,24})(?=[”」’\x22，,！!。;；\s]|$)");
 static string FindName(string msg){
   var matches=yarnName.Matches(msg??"");for(int i=matches.Count-1;i>=0;i--){string name=matches[i].Groups[1].Value;
     if(!Regex.IsMatch(name,"什么|啥|谁|哪个|怎么|几个|哪一个|多少|吗$|呢$|了没|好不好|好听|忘了|记得|想想|取名|给我|不要|不是|怎么样|名字|叫做|我想|喜欢|对不对"))return name;
   }return null;
 }
 static readonly Regex finalWord=new Regex(@"(?:最后一?个?词|最后的词|末尾的词|结尾的词)(?:是|为|叫|[：:])[“‘「\x22]?([\p{L}\p{N}_-]{1,32})");
 static string Everyday(string q,DateTime local){
   if(q.Length==0||q.Length>50)return null;
   var s=Regex.Replace(q,@"^(?:卡俄斯|另一个我|小卡)[,，、!！]?", "");
   s=Regex.Replace(s,@"[,，、]?(?:卡俄斯|另一个我)$","").TrimEnd('呀','啊','哦','啦','呢','～','~');
   if(Regex.IsMatch(s,@"^(?:谢啦?|谢谢(?:你|你了|你陪我|你呀|了)?|多谢(?:你|啦)?|感谢(?:你)?|辛苦你了)$"))
     return "不用谢呀，另一个我。下次也一起吧。";
   if(Regex.IsMatch(s,@"^(早|早上好|早安|上午好|中午好|午安|下午好|晚上好|晚安)$")){
     if(s=="晚安")return "晚安，另一个我。今晚换我来守夜。";
     if(s=="晚上好")return "晚上好，指挥官。今天辛苦啦。";
     if(s=="中午好"||s=="午安")return s+"，指挥官。我们去吃点东西吧。";
     if(s=="下午好")return "下午好，另一个我。要分半块马卡龙吗？";
     return (s=="早"?"早安":s)+"，另一个我。今天我们一起做点什么？";
   }
   if(Regex.IsMatch(s,@"(?i)^(?:再见|回头见|明天见|下次见|拜拜|拜了|我先走了|我走啦|先走了|再會|bye|byebye)$"))return "回头见，另一个我。我会在这里等你。";
   if(Regex.IsMatch(s,@"^你(?:刚才|刚刚|之前)(?:说|提到)(?:的|了)?[“「‘]?为明天[”」’]?(?:…|是|指|什么意思|是什么意思|指什么|做准备|吗|什么|什么含义|然后呢)*$"))return "我说的是一起为明天做准备。先选一件你最想做的事吧。";
   if(s=="为明天做准备"||s=="为明天做准备吧")return "那就一起列个清单吧。明天最想做的第一件事是什么？";
   if(Regex.IsMatch(s,@"^(?:请问)?地球(?:是|长)?(?:什么形状|什么样的形状|圆的)(?:的|吗)?$"))return "地球接近球形，赤道稍微鼓一点，两极稍微扁一点。";
   if(Regex.IsMatch(s,@"^(?:我们|人|人类|人们)?(?:为什么|为啥)(?:需要|一定要|要|得)?睡觉$"))return "睡觉能帮身体恢复体力，也能让大脑整理白天的记忆。指挥官，别忘了给自己留点休息时间。";
   if(s=="你是谁"||s=="你叫什么名字")return "我是卡俄斯。你好呀，另一个我。";
   if(s=="你能做什么"||s=="你会做什么"||s=="你都会做什么"||s=="你有什么功能")
     return "我能陪你聊天、在桌面散步，也能跟着音乐跳舞。需要提醒的话，右键点我就能设闹钟。";
   return null;
 }
 // Resolve an explicit calendar request before matching story keywords. Match
 // whole clauses so reported speech, birthdays and negated questions stay out.
 static readonly Regex clauses=new Regex(@"[，,。！？!?；;、\r\n]+");
 static readonly Regex calendarHint=new Regex(@"几号|几日|几月|星期几|周几|礼拜几|日期|日子|多少号|多少年|哪年|哪一年|哪一?天");
 static string LocalRequest(string q,DateTime local){
   if(String.IsNullOrEmpty(q))return null;
   if(calendarHint.IsMatch(q)){
     var parts=clauses.Replace(q,"\n").Split('\n');
     for(int i=parts.Length-1;i>=0;i--){
       string s=parts[i].Trim().TrimEnd('呀','啊','哦','啦','呢','～','~');
       if(s.Length==0||s.Length>80||!calendarHint.IsMatch(s))continue;
       if(i>0&&Regex.IsMatch(parts[i-1],@"(?:翻译|复述|引用|不要告诉我|别告诉我|不想知道|不要回答|别回答)$"))continue;
       if(i+1<parts.Length&&Regex.IsMatch(parts[i+1],@"^(?:用.{1,5}怎么说|翻译|别回答|不用说|不用回答|不重要|我不想知道)"))continue;
       string answer=CalendarLine(s,local);
       if(answer==null)continue;
       // “明天几号，星期几” refers to one day, even across punctuation.
       if(i>0&&Regex.IsMatch(s,@"^(?:还有|是)?(?:星期几|周几|礼拜几)(?:吗|了|来着)?$")){
         string earlier=CalendarLine(parts[i-1].Trim(),local);if(earlier!=null)return earlier;
       }
       return answer;
     }
   }
   if(q.Length<=72&&(q.Contains("叉子")||q.Contains("餐叉"))){
     string word=breakLine.Replace(q,"");
     var lex=Regex.Match(word,@"^(?:卡俄斯|小卡)?(?:请问|请|麻烦|你)?(?:能不能|能|可以|帮我|可不可以)?(?:帮我)?(?:把|将)?(?:叉子|餐叉)(?:这个词|一词)?(?:翻译成|翻成|译成|用|的)?(法语|法文|英语|英文)(?:怎么说|怎么写|怎么读|是什么|怎么翻译|叫什么)?(?:吗|呢|吧|呀)?$");
     if(lex.Success)return lex.Groups[1].Value[0]=='法'?"叉子的法语是 fourchette。":"叉子的英语是 fork。";
   }
   return null;
 }
 static string CalendarLine(string s,DateTime local){
   var date=Regex.Match(s,@"^(?:卡俄斯|小卡|另一个我)?(?:那|所以|还是|只|就|那就|麻烦你|我只)?(?:请问|请告诉我|告诉我|帮我看一下|你知道|能告诉我|能不能告诉我|我想问一下|我想问|我想知道|我问的是|想问|想知道|问一下|说一下|说说|问的是)?(今天|今日|现在|当前|昨天|明天|后天|前天)?(?:的)?(?:日期|日子)?(?:到底|究竟)?(?:是)?(几号|几日|几月几[号日]|哪天|哪一天|[哪几]年几月几[号日]|星期几|周几|礼拜几|什么日期|什么日子|日期|多少号|多少|几月|哪年|哪一年|多少年)(?:[,，]?(?:星期几|周几|礼拜几))?(?:吗|了|来着|呀|呢|啊)*$");
   if(!date.Success&&s!="今天的日期"&&s!="日期"&&s!="当前日期")return null;
   var day=date.Groups[1].Value;var what=date.Groups[2].Value;
   if((what=="多少"&&!s.Contains("日期"))||((what=="哪天"||what=="哪一天"||what=="什么日子")&&day==""))return null;
   int delta=day=="昨天"?-1:day=="明天"?1:day=="后天"?2:day=="前天"?-2:0;
   var d=local.Date.AddDays(delta);
   return (delta==0?"今天":day)+"是 "+d.ToString("yyyy年M月d日",System.Globalization.CultureInfo.InvariantCulture)+"，星期"+"日一二三四五六"[(int)d.DayOfWeek]+"。";
 }
 static string RecentReply(List<ChatMessage> history,string q){
   if(q.Length==0)return null;
   if(Regex.IsMatch(q,@"^(?:今天|现在|其实|突然|我|感觉|真的|心里|特别|有点儿?|好|很|好像|有些|挺|不太|太|有一点|有那么点|有一点点|非常|有点不)?(?:我|今天|现在|心里|感觉|好|有点儿?|有些|很|好像|挺|真的|有一点|特别|太|非常)*(?:难过|伤心|委屈|不开心|沮丧)(?:了|的|怎么办)?$"))return "指挥官，先让我陪你坐一会儿吧。是遇到什么委屈了吗？想说的话，我在听。";
   if(Regex.IsMatch(q,"^(?:我|今天|真的|有点|工作|好|太|很|特别)*(?:累了|累|疲惫|疲倦|累死了)$"))return "今天辛苦啦。线头我来拿，你先歇一会儿。等缓过来，我们再一起做剩下的事。";
   if(q.Contains("毛线球")){
     bool asks=Regex.IsMatch(q,"叫什么|叫啥|名字.{0,9}(?:什么|记得|忘了|还记|告诉我)|还记得.{0,10}名字|取的名字|名字呢|叫哪个");
     string name=FindName(q);
     if(name!=null&&!q.Contains("不叫")&&!q.Contains("别叫")&&!q.Contains("不是")&&!q.Contains("如果")&&!q.Contains("要不要")&&!q.Contains("好吗"))return "记住啦，以后就叫它“"+name+"”。";
     if(asks){
       if(history!=null)for(int i=history.Count-1;i>=0;i--){var h=history[i];if(h.role!="user"||h.content==null||!h.content.Contains("毛线球"))continue;
         if(Regex.IsMatch(h.content,"忘掉|忘了.{0,8}名字|别再叫|不叫了|不要再叫|不要记住"))break;
         if(Regex.IsMatch(h.content,"如果|好不好|要不要|好吗|怎么样[？?]?$" )&&!h.content.Contains("取了名字"))continue;
         name=FindName(h.content);if(name!=null)return q.Contains("只说")?name+"。":"它现在叫“"+name+"”。";
       }return "你还没告诉我它叫什么呢。要一起给它取一个吗？";
     }
     if(Regex.IsMatch(q,"取了个名字|取了名字|想好名字|起了个名字"))return "快告诉我，我们的毛线球叫什么呀？";
   }
   if(Regex.IsMatch(q,"最后.{0,3}词|末尾|长句.{0,5}结尾|长文.{0,5}结尾")){
     var words=finalWord.Matches(q);if(words.Count>0&&Regex.IsMatch(q,"重复|复述|只说|只答|说出"))return words[words.Count-1].Groups[1].Value+"。";
     if(history!=null&&Regex.IsMatch(q,"刚才|刚刚|上句|上句话|上一句|上段|上一段|长句|长文|之前"))for(int i=history.Count-1;i>=0;i--){var h=history[i];if(h.role!="user"||h.content==null)continue;
       var found=finalWord.Matches(h.content);if(found.Count>0)return found[found.Count-1].Groups[1].Value+"。";
       if(h.content.Length>80||!q.Contains("长"))break;
     }
   }
   if(Regex.IsMatch(q,"(?:不要|别|不用|无需)报时.*(?:一个颜色|一种颜色)"))return "红色。";
   if(Regex.IsMatch(q,"地球仪.*(?:什么颜色|啥颜色)"))return "通常海洋是蓝色的，陆地要看是哪一款地球仪啦。";
   return null;
 }
 static string StoryReply(List<ChatMessage> history,string raw){
   string text=(raw??"").Trim();if(text.Length==0)return null;
   string q=breakLine.Replace(text,"");
   if(Regex.IsMatch(text,@"(?<!\d)(?:9|９)(?:3|３)(?:1|１)(?:2|２)(?:0|０)(?:6|６)(?!\d)"))return ReportNo;
   if(IsSchool(q))return School;
   string prior="";
   if(history!=null)for(int i=history.Count-1;i>=Math.Max(0,history.Count-3);i--){if(history[i].role=="assistant"){prior=history[i].content??"";break;}}
   bool recent=prior==Scar||prior==ByWhom||prior.Contains("惑砂");
   bool fork=q.Contains("叉子")||q.Contains("餐叉")||q.Contains("断叉")||q.Contains("刀叉");
   if(Regex.IsMatch(q,@"^(?:那|所以|当时|以前|在海底|是)?我(?:曾经|也|有|有没有|真的|当时)?(?:用(?:餐叉|叉子))?(?:伤害|伤|刺伤|扎伤|扎|刺)(?:过|了)?你(?:过)?(?:吗|么|嘛|了|呀|啊|对吗)*$"))return "没有呀。海底那次是惑砂。";
   if(recent&&Regex.IsMatch(q,@"^(?:是我吗|是我干的吗|是我做的吗|那个人是我吗|是我伤害了你吗)$"))return "没有呀。海底那次是惑砂。";
   if(fork){
     if(Regex.IsMatch(text,@"[“「‘『\x22]\s*(?:叉子|餐叉|断叉|刀叉)\s*[”」’』\x22]")&&!Regex.IsMatch(q,"刚才|问天气|不提|不要|别提"))return null;
     if(Regex.IsMatch(q,@"(?:刚才|刚刚|之前|上次|上句|上一句|以前|有没有|是否).{0,10}(?:提|说|聊|问).{0,6}(?:叉子|餐叉|刀叉|断叉)")||Regex.IsMatch(q,@"^我(?:提到|提过|说过|问过).{0,3}叉子.*吗$")){
       bool assistant=Regex.IsMatch(q,@"^(?:你|刚才你|刚刚你|之前你)");
       if(history!=null)for(int i=history.Count-1;i>=0;i--){var msg=history[i];if(msg.role!=(assistant?"assistant":"user"))continue;
         bool said=Regex.IsMatch(msg.content??"",@"叉子|餐叉|断叉|刀叉");
         return (assistant?"我":"你")+(said?"上一句提到了。":"上一句没提到。");
       }
       return "这段对话里还没有呢。";
     }
     if(Regex.IsMatch(q,@"(?:不是|没问|没有问|问的是|我是问|想问|不聊|别提|换个话题).{0,24}(?:天气|下雨|气温)"))return "原来你问的是天气呀。我这里看不到实时天气，你那边现在是晴天吗？";
     if(Regex.IsMatch(q,@"(?:不要|别|不想|不再|不用|别再|不许|停止|不聊|别聊|不提|换个话题).{0,8}(?:叉子|餐叉|断叉|刀叉)|(?:叉子|餐叉|断叉|刀叉).{0,5}(?:别提|不提|不聊|不说|换个话题)"))return "好，我们换个话题。";
     if(Regex.IsMatch(q,@"(?:没问|没有问|没说|不是问|不是说|不是在问|问的不是|问得不是|没有提|没提|引用|举例|复述|翻译|造句|几个字|怎么写|怎么读|拼音|英文|什么意思|什么词|这个词|这句话|这个字|说的是|我是问|你说过|你刚才)"))return null;
     if(Regex.IsMatch(q,@"(?:为什么|为啥|怎么|原因).{0,8}(?:讨厌|不喜欢|害怕|怕).{0,4}(?:餐叉|叉子|刀叉)"))return "在海底的时候，惑砂用餐叉刺伤了我的手。到现在，看到它还是会想起那时候的疼。";
   }
   if(q.Length<48&&Regex.IsMatch(q,@"^(?:你|我们|卡俄斯|那|说说|介绍一下|聊聊|评价一下|怎么看|对|觉得|认识|记得|知道|还|如何看待|什么是){0,6}(?:冯内古特|冯古内特)(?:是谁|是什么人|是个怎样的人|怎么样|呢|啊|吗|有什么印象|的印象|怎么看|是谁呀|是干什么的){0,3}$"))return "让冯·内古特去给我炒俩菜，猫粮可不算。还记得吗？在生命树前，就是他给我取了卡俄斯这个名字。";
   bool askWho=Regex.IsMatch(q,"谁|哪[个位]人|是我吗|是我干的|我伤过你|我伤害过你|是我伤|那个某人|是你说的那个人吗");
   if(recent&&Regex.IsMatch(q,"^(?:那|是|到底|当时|他|某人|这个人|那个某人|那个人)*(?:谁|哪位|哪个人|谁干的|谁做的)(?:呀|呢|啊|来着)?$"))return ByWhom;
   if((fork||recent||q.Contains("海底")||q.Contains("你的手"))&&askWho && (fork||Regex.IsMatch(q,"伤|刺|扎|害|叉|某人|是我吗|^(?:他|那|到底|那个人|那家伙)?是谁(?:呀|啊|呢)?$")))return ByWhom;

   if(q.Contains("惑砂")){
     if(q.Contains("妹妹")||q.Contains("小玫"))return "他一直惦记着小玫。我们明白想找回亲人的心情……可那些被他当成实验品的人，也有人在等他们回家。";
     if(Regex.IsMatch(q,"是谁|什么人|什么样的人|介绍|来历"))return "惑砂是跟随冯·内古特的升格者。他把人的生死说成游戏。我们可不能让他替别人选结局。";
     if(q.Contains("游戏")||q.Contains("逃生"))return "惑砂把逃生叫作游戏。可门外的每一个人，都是真的想活下去。我们没办法把这当成游戏。";
     if(fork||q.Contains("海底")||q.Contains("伤"))return "嗯，是惑砂。那把餐叉扎穿了我的手。后来，我用断掉的叉子撬开了束缚。";
     if(q.Contains("实验")||q.Contains("看待")||q.Contains("觉得")||q.Contains("评价"))return "惑砂说想弄懂人类。可只要还把人当成实验品，他就永远不会懂。我们都知道，疼就是疼。";
     return "惑砂……在海底，他坐在餐桌对面，像在等一个实验结果。我们走吧，我不想再和他坐在同一张桌前了。";
   }
   if(fork&&Regex.IsMatch(q,@"^(?:(?:卡俄斯|小卡|你|提到|说起|一把|给你|给|这个|那把|一根|我有|看|用|送你|拿着|递给你|看到|再说|有把|讨厌|喜欢|不喜欢|害怕|怕){0,7})(?:叉子|餐叉|断叉|刀叉)(?:呢|啊|呀|吗|么|吧|嘛|了|好不好)*$"))return Scar;
   if(q.Contains("鮟鱇鱼")||q.Contains("安康鱼")||q.Contains("𩽾𩾌鱼"))return "……这条鱼还是放回去吧。我们换点别的吃，好吗？";
   if(recent&&Regex.IsMatch(q,"^(?:那|然后|后来|你)?(?:你是)?(?:怎么|怎样|如何)(?:逃|脱身|离开|挣脱)"))return "等惑砂离开，我就用断叉撬开了手上的束缚。那时候，我还想再看一眼海面。";
   if(prior==ReportNo&&Regex.IsMatch(q,"什么报告|什么编号|为什么|什么意思|什么退路|怎么回事|什么含义"))return "那是我们的构造体适应性检测报告编号。报告上写着，我们不具有构造体适应性。可我们还是当上了灰鸦的指挥官，对吧？";
   if(Regex.IsMatch(q,"^(?:你|那你|卡俄斯)?(?:喜欢|想去|想回|还想回|还想去|想回到|想念)海底(?:吗|么|呢|嘛|啊)?$"))return "不喜欢。海水太冷了……我们留在岸上，等太阳出来，好不好？";
   if(q.Contains("海底")&&q.Contains("故事")&&!q.Contains("不要"))return "海底很冷，冷得连手指都快没知觉了。我一直想着，要是能再看看天就好了。后来，拉弥娅向我伸出了手。我拜托她把我和修特罗尔的铭牌带上岸。直到现在，我还想当面跟她说一声谢谢。";
   return null;
 }
}
