using GRF.Core;
using GRF.FileFormats.LubFormat;
using HtmlAgilityPack;
using KorDB.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Utilities.Parsers.Lua;
using Utilities.Parsers.Lua.Structure;
using YamlDotNet.Serialization;
using Path = System.IO.Path;

namespace KorDB.View
{
    /// <summary>
    /// DB.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class DB : Window
    {

        // SHBrowseForFolder를 위한 구조체 및 함수 선언
        [DllImport("shell32.dll")]
        public static extern IntPtr SHBrowseForFolder(ref BROWSEINFO bi);

        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        public static extern bool SHGetPathFromIDList(IntPtr pidl, StringBuilder pszPath);

        public struct BROWSEINFO
        {
            public IntPtr hwndOwner;
            public IntPtr pidlRoot;
            public string pszDisplayName;
            public string lpszTitle;
            public uint ulFlags;
            public IntPtr lpfn;
            public IntPtr lParam;
            public int iImage;
        }
        private string rAthena;
        private string Ragnarok;

        private readonly Cursor _hoverCursor;
        private readonly Cursor _pressCursor;

        public DB()
        {
            InitializeComponent();
            this.Cursor = new Cursor(Application.GetResourceStream(new Uri("pack://application:,,,/Resources/cursors.ani")).Stream);
            _hoverCursor = new Cursor(Application.GetResourceStream(new Uri("pack://application:,,,/Resources/Hand1.cur")).Stream);
            _pressCursor = new Cursor(Application.GetResourceStream(new Uri("pack://application:,,,/Resources/Hand2.cur")).Stream);

            ReadINI(@"yaml.ini");
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            BtnRathena.Cursor = _hoverCursor;
            BtnRagnarok.Cursor = _hoverCursor;
            Button.Cursor = _hoverCursor;
            CloseButton.Cursor = _hoverCursor;
            MinimizeButton.Cursor = _hoverCursor;
            BtnRathena.PreviewMouseDown += (s, p) => BtnRathena.Cursor = _pressCursor;
            BtnRathena.PreviewMouseUp += (s, p) => BtnRathena.Cursor = _hoverCursor;
            BtnRagnarok.PreviewMouseDown += (s, p) => BtnRagnarok.Cursor = _pressCursor;
            BtnRagnarok.PreviewMouseUp += (s, p) => BtnRagnarok.Cursor = _hoverCursor;
            Button.PreviewMouseDown += (s, p) => Button.Cursor = _pressCursor;
            Button.PreviewMouseUp += (s, p) => Button.Cursor = _hoverCursor;
            CloseButton.PreviewMouseDown += (s, p) => CloseButton.Cursor = _pressCursor;
            CloseButton.PreviewMouseUp += (s, p) => CloseButton.Cursor = _hoverCursor;
        }

        private void ReadINI(string filename)
        {
            try
            {
                if (File.Exists(filename))
                {
                    using (StreamReader reader = new StreamReader(filename))
                    {
                        string line = reader.ReadLine();
                        string[] paths = line.Split('\t');
                        TxbRathena.Text = paths[0];
                        rAthena = paths[0];
                        TxbRagnarok.Text = paths[1];
                        Ragnarok = paths[1];
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError("설정 읽기 실패", ex);
            }
        }

        private void WriteINI(string filename)
        {
            using (StreamWriter writer = new StreamWriter(filename, false))
            {
                writer.WriteLine($"{rAthena}\t{Ragnarok}");
            }
        }

        private void ShowError(string context, Exception exception)
        {
            TxbStatus.Text = $"{context}: {exception.Message}";
        }

        //선택된 폴더명 가져오기
        private string GetFolderName()
        {
            BROWSEINFO bi = new BROWSEINFO
            {
                ulFlags = 0x0001, // BIF_RETURNONLYFSDIRS 옵션
                lpszTitle = "폴더 선택"
            };
            IntPtr pidl = IntPtr.Zero;

            try
            {
                pidl = SHBrowseForFolder(ref bi);
                if (pidl != IntPtr.Zero)
                {
                    StringBuilder path = new StringBuilder(260); // MAX_PATH
                    if (SHGetPathFromIDList(pidl, path))
                    {
                        return path.ToString();
                    }
                    else
                    {
                        return null;
                    }
                }
                else
                {
                    return null;
                }
            }
            catch (Exception ex)
            {
                ShowError("폴더 선택 실패", ex);
                return null;
            }
            finally
            {
                // 메모리 해제
                if (pidl != IntPtr.Zero)
                {
                    Marshal.FreeCoTaskMem(pidl);
                }
            }
        }

        private void BtnRathena_Click(object sender, RoutedEventArgs e)
        {
            TxbRathena.Text = GetFolderName();
        }

        private void BtnRagnarok_Click(object sender, RoutedEventArgs e)
        {
            TxbRagnarok.Text = GetFolderName();
        }

        private void ChangeIsChecked(bool check)
        {
            Button.IsEnabled = check;
            CkbEquip.IsEnabled = check;
            CkbUsable.IsEnabled = check;
            CkbEtc.IsEnabled = check;
            CkbMob.IsEnabled = check;
            CkbSkill.IsEnabled = check;
        }

        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxbRathena.Text))
            {
                TxbStatus.Text = "rAthena 폴더를 선택하세요.";
                return;
            }

            if (string.IsNullOrWhiteSpace(TxbRagnarok.Text))
            {
                TxbStatus.Text = "Ragnarok 폴더를 선택하세요.";
                return;
            }

            rAthena = TxbRathena.Text;
            Ragnarok = TxbRagnarok.Text;
            bool[] bools =
            {
                CkbEquip.IsChecked == true,
                CkbEtc.IsChecked == true,
                CkbUsable.IsChecked == true,
                CkbMob.IsChecked == true,
                CkbSkill.IsChecked == true
            };

            ChangeIsChecked(false);
            TxbStatus.Text = string.Empty;
            Exception settingsError = null;

            try
            {
                try
                {
                    WriteINI(@"yaml.ini");
                }
                catch (Exception ex)
                {
                    settingsError = ex;
                }

                await YamlOperation(bools);
            }
            catch (Exception ex)
            {
                ShowError("변환 실패", ex);
            }
            finally
            {
                PgbStatus.IsIndeterminate = false;
                PgbStatus.Visibility = Visibility.Collapsed;
                PgbStatus.Value = 0;
                ChangeIsChecked(true);

                if (settingsError != null)
                {
                    string message = $"설정 저장 실패: {settingsError.Message}";
                    TxbStatus.Text = string.IsNullOrEmpty(TxbStatus.Text)
                        ? message
                        : $"{TxbStatus.Text} / {message}";
                }
            }
        }

        private async Task YamlOperation(bool[] bools)
        {
            // 파일 경로
            string lubpath = Ragnarok + @"\System\iteminfo_true.lub";
            string equip = rAthena + @"\db\re\item_db_equip.yml";
            string etc = rAthena + @"\db\re\item_db_etc.yml";
            string usable = rAthena + @"\db\re\item_db_usable.yml";
            string mob = rAthena + @"\db\re\mob_db.yml";
            string skill = rAthena + @"\db\re\skill_db.yml";
            string dataGrf = Ragnarok + @"\data.grf";

            List<Iteminfo> iteminfos = new List<Iteminfo>();
            List<Body> mobDb = new List<Body>();
            List<Skill> skillDb = new List<Skill>();

            TxbStatus.Text = "data.grf 확인 중입니다.";
            if (!File.Exists(dataGrf))
            {
                throw new FileNotFoundException($"data.grf 파일을 찾을 수 없습니다: {dataGrf}", dataGrf);
            }

            using (GrfHolder grf = new GrfHolder(dataGrf))
            {
                if (string.Concat(grf.Header.Magic) != "Event Horizon\0c\0")
                {
                    throw new InvalidDataException($"유효한 data.grf 파일이 아닙니다: {dataGrf}");
                }

                PgbStatus.Visibility = Visibility.Visible;

                if (bools[0] == true || bools[1] == true || bools[2] == true) // item_db
                {
                    TxbStatus.Text = "iteminfo_true.lub 디컴파일 중입니다.";
                    PgbStatus.IsIndeterminate = true;
                    LuaList luaList = await ConvertClassItemInfor(lubpath);
                    PgbStatus.IsIndeterminate = false;
                    TxbStatus.Text = "iteminfo_true.lub 디컴파일 완료했습니다.";
                    TxbStatus.Text = "iteminfo_true.lub 파싱 중입니다.";
                    iteminfos = await ConvertLuaListToItemInfos(luaList);
                    TxbStatus.Text = "iteminfo_true.lub 파싱이 완료되었습니다.";
                }

                if (bools[3] == true) // mob_db
                {
                    TxbStatus.Text = "웹에서 몹이름을 가져오는 중입니다.";
                    mobDb = await GetMobFromWeb(mob);
                    TxbStatus.Text = "웹에서 몹이름 가져오기를 완료했습니다.";
                    TxbStatus.Text = "data.grf에서 몹이름을 가져오는 중입니다.";
                    mobDb = await ConvertMob(grf, mobDb);
                    TxbStatus.Text = "data.grf에서 몹이름 가져오기를 완료했습니다.";
                }

                if (bools[4] == true) // skill
                {
                    TxbStatus.Text = "data.grf에서 스킬을 가져오는 중입니다.";
                    skillDb = await GetSkill(grf);
                    TxbStatus.Text = "data.grf에서 스킬 가져오기를 완료했습니다.";
                }
            }

            if (bools[0])
            {
                TxbStatus.Text = "item_db_equip.yml 변환하는 중입니다.";
                await ConvertYamlFile(equip, (path, writer) => ConvertHangul(path, writer, iteminfos));
                TxbStatus.Text = "item_db_equip.yml 변환이 완료되었습니다.";
            }
            if (bools[1])
            {
                TxbStatus.Text = "item_db_etc.yml 변환하는 중입니다.";
                await ConvertYamlFile(etc, (path, writer) => ConvertHangul(path, writer, iteminfos));
                TxbStatus.Text = "item_db_etc.yml 변환이 완료되었습니다.";
            }
            if (bools[2])
            {
                TxbStatus.Text = "item_db_usable.yml 변환하는 중입니다.";
                await ConvertYamlFile(usable, (path, writer) => ConvertHangul(path, writer, iteminfos));
                TxbStatus.Text = "item_db_usable.yml 변환이 완료되었습니다.";
            }
            if (bools[3])
            {
                TxbStatus.Text = "mob_db.yml 변환하는 중입니다.";
                await ConvertYamlFile(mob, (path, writer) => ConvertMobHangul(path, writer, mobDb));
                TxbStatus.Text = "mob_db.yml 변환이 완료되었습니다.";
            }
            if (bools[4])
            {
                TxbStatus.Text = "skill_db.yml 변환하는 중입니다.";
                await ConvertYamlFile(skill, (path, writer) => ConvertSkillHangul(path, writer, skillDb));
                TxbStatus.Text = "skill_db.yml 변환이 완료되었습니다.";
            }
        }

        private async Task ConvertYamlFile(string filePath, Func<string, TextWriter, Task> convert)
        {
            string temporaryPath = Path.Combine(Path.GetDirectoryName(filePath), Path.GetRandomFileName());
            FileStream temporaryFile = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);

            try
            {
                using (temporaryFile)
                using (StreamWriter writer = new StreamWriter(temporaryFile, Encoding.GetEncoding(949)))
                {
                    await convert(filePath, writer);
                }

                File.Replace(temporaryPath, filePath, null);
            }
            catch
            {
                try
                {
                    File.Delete(temporaryPath);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    System.Diagnostics.Debug.WriteLine(ex);
                }

                throw;
            }
        }

        private async Task<LuaList> ConvertClassItemInfor(string filePath)
        {
            LuaList inforlist = new LuaList();
            await Task.Run(() =>
            {
                byte[] bytes = File.ReadAllBytes(filePath);
                Lub lub = new Lub(bytes);
                byte[] data = Encoding.GetEncoding(949).GetBytes(lub.Decompile());

                LuaList list = new LuaList();
                using (Stream stream = new MemoryStream(data))
                {
                    using (LuaReader reader = new LuaReader(stream, Encoding.GetEncoding(949)))
                    {
                        list = reader.ReadAll();
                    }
                }

                inforlist = (LuaList)((LuaKeyValue)list.Variables[0]).Value;
            });
            return inforlist;
        }

        private async Task<List<Iteminfo>> ConvertLuaListToItemInfos(LuaList luaList)
        {
            // IProgress<int>를 통해 UI 업데이트 (프로그래스바의 Value 갱신)
            IProgress<int> progressReporter = new Progress<int>(value => PgbStatus.Value = value);

            List<Iteminfo> itemInfos = new List<Iteminfo>();
            int i = 0;
            int count = luaList.Variables.Count();

            // LuaList 내부의 각 LuaKeyValue 객체를 ItemInfo 객체로 변환
            foreach (LuaKeyValue keyValue in luaList.Variables.Cast<LuaKeyValue>())
            {
                Iteminfo itemInfo = new Iteminfo();
                // keyValue.Value가 LuaList 이면 propertiesList로 할당

                await Task.Run(() =>
                {
                    if (keyValue.Value is LuaList propertiesList)
                    {
                        // Key 값을 id로 변환
                        itemInfo.id = Int32.Parse(keyValue.Key.Trim('[').Trim(']')); // 대괄호 제거

                        // 각 속성 값을 적절한 ItemInfo 속성에 매핑
                        foreach (LuaKeyValue property in propertiesList.Variables.Cast<LuaKeyValue>())
                        {
                            switch (property.Key)
                            {
                                case "unidentifiedDisplayName":
                                    itemInfo.unidentifiedDisplayName = property.Value.ToString().Trim('"');
                                    break;
                                case "unidentifiedResourceName":
                                    itemInfo.unidentifiedResourceName = property.Value.ToString().Trim('"');
                                    break;
                                case "unidentifiedDescriptionName":
                                    if (property.Value is LuaList undescriptionList)
                                    {
                                        string undescription = BuildDescriptionFromLuaList(undescriptionList);
                                        itemInfo.unidentifiedDescriptionName = undescription;
                                    }
                                    break;
                                case "identifiedDisplayName":
                                    itemInfo.identifiedDisplayName = property.Value.ToString().Trim('"');
                                    break;
                                case "identifiedResourceName":
                                    itemInfo.identifiedResourceName = property.Value.ToString().Trim('"');
                                    break;
                                case "identifiedDescriptionName":
                                    if (property.Value is LuaList descriptionList)
                                    {
                                        string description = BuildDescriptionFromLuaList(descriptionList);
                                        itemInfo.identifiedDescriptionName = description;
                                    }
                                    break;
                                case "slotCount":
                                    itemInfo.slotCount = Int32.Parse(property.Value.ToString().Trim('"'));
                                    break;
                                case "ClassNum":
                                    itemInfo.ClassNum = Int32.Parse(property.Value.ToString().Trim('"'));
                                    break;
                                case "costume":
                                    itemInfo.costume = bool.Parse(property.Value.ToString().Trim('"'));
                                    break;
                                case "EffectID":
                                    itemInfo.EffectID = Int32.Parse(property.Value.ToString());
                                    break;
                            }
                        }
                        itemInfos.Add(itemInfo); // 변환된 ItemInfo 객체를 리스트에 추가
                    }
                });
                i++;
                int progressValue = i * 100 / count;
                ((IProgress<int>)progressReporter).Report(progressValue);
            }
            return itemInfos;
        }

        private string BuildDescriptionFromLuaList(LuaList descriptionList)
        {
            StringBuilder descriptionBuilder = new StringBuilder();
            foreach (var item in descriptionList.Variables)
            {
                if (item is LuaValue luaValue) // item이 LuaValue이면 luaValue로 할당
                {
                    // 따옴표를 제거하고 각 값 사이에 줄바꿈을 추가
                    descriptionBuilder.Append(luaValue.Value.Trim('"'));
                    descriptionBuilder.Append("\n");
                }
            }
            // 끝의 공백 및 마지막 개행 문자(\n) 제거
            return descriptionBuilder.ToString().Trim();
        }

        private async Task<List<Body>> GetMobFromWeb(string filePath)
        {
            // 몹 DB Class 인스텬스 생성
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"YAML 파일을 찾을 수 없습니다: {filePath}");
            }

            // IProgress<int>를 통해 UI 업데이트 (프로그래스바의 Value 갱신)
            IProgress<int> progressReporter = new Progress<int>(value => PgbStatus.Value = value);

            var deserializer = new DeserializerBuilder().Build();
            List<Body> mobDb;
            using (StreamReader reader = OpenYamlReader(filePath))
            {
                mobDb = deserializer.Deserialize<MobDB>(reader).Body;
            }

            HtmlWeb web = new HtmlWeb();
            Regex regex = new Regex(@"monsterID=([^""]+)");

            for (int i = 1; i <= 314; i++)
            {
                string url = "https://ro.gnjoy.com/guide/runemidgarts/monsterlist.asp?curpage=" + i.ToString();

                await Task.Run(() =>
                {
                    var doc = web.Load(url);
                    IEnumerable<HtmlNode> nodes = doc.DocumentNode.Descendants().Where(n => n.HasClass("left"));
                    //if (!nodes.Any()) { break; }

                    foreach (HtmlNode node in nodes)
                    {
                        Match match = regex.Match(node.InnerHtml);
                        string aegisName = match.Groups[1].Value;
                        var mob = mobDb.FirstOrDefault(x => x.AegisName.Equals(aegisName, StringComparison.OrdinalIgnoreCase));
                        if (mob != null)
                        {
                            mob.Name = node.InnerText;
                        }
                    }
                });
                int progressValue = i * 100 / 314;
                ((IProgress<int>)progressReporter).Report(progressValue);
            }

            return mobDb;
        }
      
        private static byte[] DecompressGrfEntry(FileEntry entry, string fileName)
        {
            if (entry == null)
            {
                throw new FileNotFoundException($"data.grf에서 '{fileName}' 파일을 찾을 수 없습니다.", fileName);
            }

            byte[] data;
            try
            {
                data = entry.GetDecompressedData();
            }
            catch (Exception ex)
            {
                throw new InvalidDataException(
                    $"data.grf의 '{entry.RelativePath}' 압축 해제 실패: {ex.Message}", ex);
            }

            if (data == null || data.Length == 0)
            {
                throw new InvalidDataException($"data.grf의 '{entry.RelativePath}' 압축 해제 결과가 비어 있습니다.");
            }

            return data;
        }

        private async Task<List<Body>> ConvertMob(GrfHolder grf, List<Body> mob)
        {
            // IProgress<int>를 통해 UI 업데이트 (프로그래스바의 Value 갱신)
            IProgress<int> progressReporter = new Progress<int>(value => PgbStatus.Value = value);

            const string fileName = "navi_mob_krpri.lub";
            FileEntry entry = grf.FileTable.Entries.FirstOrDefault(
                file => file.RelativePath.EndsWith(fileName, StringComparison.OrdinalIgnoreCase));
            byte[] lubData = DecompressGrfEntry(entry, fileName);
            string luaText = new Lub(lubData).Decompile();
            byte[] data = Encoding.GetEncoding(949).GetBytes(luaText);

            LuaList lualist = new LuaList();
            using (Stream stream = new MemoryStream(data))
            {
                using (LuaReader reader = new LuaReader(stream, Encoding.GetEncoding(949)))
                {
                    lualist = reader.ReadAll();
                }
            }
            var moblist = ((LuaList)((LuaKeyValue)lualist.Variables[0]).Value).Variables;

            int i = 0;
            int count = moblist.Count;
            foreach (var item in moblist)
            {
                await Task.Run(() =>
                {
                    var name = ((LuaList)item).Variables[4].ToString().Trim('"');
                    var aegisName = ((LuaList)item).Variables[5].ToString().Trim('"');
                    var mobdata = mob.FirstOrDefault(x => x.AegisName.Equals(aegisName, StringComparison.OrdinalIgnoreCase));
                    if (mobdata != null)
                    {
                        mobdata.Name = name;
                    }
                });
                i++;
                int progressValue = i * 100 / count;
                ((IProgress<int>)progressReporter).Report(progressValue);
            }
            return mob;
        }

        private async Task<List<Skill>> GetSkill(GrfHolder grf)
        {
            // IProgress<int>를 통해 UI 업데이트 (프로그래스바의 Value 갱신)
            IProgress<int> progressReporter = new Progress<int>(value => PgbStatus.Value = value);

            const string fileName = "skilldescript.lub";
            FileEntry entry = grf.FileTable.Entries.FirstOrDefault(file => file.RelativePath.Contains(fileName));
            byte[] bytes = DecompressGrfEntry(entry, fileName);

            Lub lub = new Lub(bytes);
            byte[] data = Encoding.GetEncoding(949).GetBytes(lub.Decompile());
            LuaList lualist = new LuaList();
            using (Stream stream = new MemoryStream(data))
            {
                using (LuaReader reader = new LuaReader(stream, Encoding.GetEncoding(949)))
                {
                    lualist = reader.ReadAll();
                }
            }
            lualist = (LuaList)((LuaKeyValue)lualist.Variables[0]).Value;

            List<Skill> skills = new List<Skill>();
            int i = 0;
            int count = lualist.Variables.Count;
            foreach (LuaKeyValue keyValue in lualist.Variables.Cast<LuaKeyValue>())
            {
                Skill skill = new Skill();
                await Task.Run(() =>
                {
                    if (keyValue.Value is LuaList propertiesList)
                    {
                        if (propertiesList.Variables.Count > 0)
                        {
                            skill.Name = keyValue.Key.Replace("SKID.", "").Trim('[', ']');
                            skill.Description = propertiesList.Variables[0].ToString().Trim('"');
                            skills.Add(skill);
                        }
                    }
                });
                i++;
                int progressValue = i * 100 / count;
                ((IProgress<int>)progressReporter).Report(progressValue);
            }
            return skills;
        }

        private static StreamReader OpenYamlReader(string filePath)
        {
            return new StreamReader(filePath, Encoding.Default, detectEncodingFromByteOrderMarks: false);
        }

        private static int CountYamlLines(string filePath)
        {
            int count = 0;
            using (StreamReader reader = OpenYamlReader(filePath))
            {
                while (reader.ReadLine() != null)
                {
                    count++;
                }
            }
            return count;
        }

        //yaml 파일 Name 한글로 변환
        private async Task ConvertHangul(string filepath, TextWriter sw, List<Iteminfo> items)
        {
            // IProgress<int>를 통해 UI 업데이트 (프로그래스바의 Value 갱신)
            IProgress<int> progressReporter = new Progress<int>(value => PgbStatus.Value = value);

            using (StreamReader sr = OpenYamlReader(filepath))
            {
                string line;
                string newLine;
                bool checkForName = false;
                string fetchedName = null;
                int number = 0;
                int count = CountYamlLines(filepath);

                while ((line = sr.ReadLine()) != null)
                {
                    await Task.Run(() =>
                    {
                        if (line.StartsWith("  - Id:"))
                        {
                            string trimed = line.Trim().Substring(6).Trim();
                            if (int.TryParse(trimed, out int idValue))
                            {
                                fetchedName = items.FirstOrDefault(x => x.id == idValue)?.identifiedDisplayName;
                            }
                            else // - Id: 숫자로 안끝나고 공백이나  주석등이 올때
                            {
                                int endIndex = trimed.IndexOfAny(new char[] { ' ', '#' });
                                idValue = int.Parse(trimed.Substring(0, endIndex));
                                fetchedName = items.FirstOrDefault(x => x.id == idValue)?.identifiedDisplayName;
                            }
                            sw.WriteLine(line);
                            checkForName = true;
                        }
                        else if (checkForName && line.StartsWith("    Name:"))
                        {
                            if (fetchedName != null)
                            {
                                int check = fetchedName.IndexOfAny(new char[] { '{', '}', ':', '[', ']', '&', '*', '#', '?', '|', '-', '<', '>', '=', '!', '%', '@' });
                                string modifiedString;
                                if (check != -1)
                                {
                                    modifiedString = $"\"{fetchedName}\"";
                                }
                                else
                                {
                                    modifiedString = fetchedName;
                                }
                                newLine = "    Name: " + modifiedString;
                                sw.WriteLine(newLine);
                            }
                            else
                            {
                                sw.WriteLine(line);
                            }
                            checkForName = false;
                        }
                        else
                        {
                            sw.WriteLine(line);
                        }
                    });
                    number++;
                    int progressValue = number * 100 / count;
                    ((IProgress<int>)progressReporter).Report(progressValue);
                }
            }
        }

        //yaml 파일 Mob 한글로 변환
        private async Task ConvertMobHangul(string filepath, TextWriter sw, List<Body> mobDb)
        {
            // IProgress<int>를 통해 UI 업데이트 (프로그래스바의 Value 갱신)
            IProgress<int> progressReporter = new Progress<int>(value => PgbStatus.Value = value);

            using (StreamReader sr = OpenYamlReader(filepath))
            {
                string line;
                string newLine;
                bool checkForName = false;
                bool checkForJanpanName = false;
                string fetchedName = null;
                int number = 0;
                int count = CountYamlLines(filepath);
                while ((line = sr.ReadLine()) != null)
                {
                    await Task.Run(() =>
                    {
                        if (line.StartsWith("    AegisName:"))
                        {
                            string trimmed = line.Trim().Substring(11).Trim();
                            string name = mobDb.FirstOrDefault(x => x.AegisName.Equals(trimmed, StringComparison.OrdinalIgnoreCase)).Name;

                            if (name != null) // 데이터가 있을 경우
                            {
                                fetchedName = name;
                            }
                            else // 데이터가 없을 경우
                            {
                                fetchedName = null;
                            }

                            sw.WriteLine(line);
                            checkForName = true;
                        }
                        else if (checkForName && line.StartsWith("    Name:"))
                        {
                            if (fetchedName != null)
                            {
                                int check = fetchedName.IndexOfAny(new char[] { '{', '}', ':', '[', ']', '&', '*', '#', '?', '|', '<', '>', '=', '!', '%', '@' });
                                if (check != -1)
                                {
                                    fetchedName = $"\"{fetchedName}\"";
                                }
                                newLine = "    Name: " + fetchedName;
                                sw.WriteLine(newLine);
                            }
                            else
                            {
                                sw.WriteLine(line);
                            }
                            checkForJanpanName = true;
                            checkForName = false;
                        }
                        else if (checkForJanpanName && line.StartsWith("    JapaneseName:"))
                        {
                            if (fetchedName != null)
                            {
                                newLine = "    JapaneseName: " + fetchedName;
                                sw.WriteLine(newLine);
                                checkForJanpanName = false;
                            }
                            else
                            {
                                sw.WriteLine(line);
                                checkForJanpanName = false;
                            }
                        }
                        else
                        {
                            checkForJanpanName = false;
                            sw.WriteLine(line);
                        }
                    });
                    number++;
                    int progressValue = number * 100 / count;
                    ((IProgress<int>)progressReporter).Report(progressValue);
                }
            }
        }

        private async Task ConvertSkillHangul(string filepath, TextWriter sw, List<Skill> skills)
        {
            // IProgress<int>를 통해 UI 업데이트 (프로그래스바의 Value 갱신)
            IProgress<int> progressReporter = new Progress<int>(value => PgbStatus.Value = value);

            string pattern = @"\s*\(.*?\)";

            using (StreamReader sr = OpenYamlReader(filepath))
            {
                string line;
                string newLine;
                string fetchedName = null;
                bool checkForName = false;
                int number = 0;
                int count = CountYamlLines(filepath);

                while ((line = sr.ReadLine()) != null)
                {
                    await Task.Run(() =>
                    {
                        if (line.StartsWith("    Name:"))
                        {
                            string trimed = line.Trim().Substring(6).Trim();
                            string description = skills.FirstOrDefault(x => x.Name.Equals(trimed, StringComparison.OrdinalIgnoreCase))?.Description;
                            if (description != null) // 데이터가 있을 경우
                            {
                                fetchedName = Regex.Replace(description, pattern, "");
                            }
                            else // 데이터가 없을 경우
                            {
                                fetchedName = null;
                            }
                            sw.WriteLine(line);
                            checkForName = true;
                        }
                        else if (checkForName && line.StartsWith("    Description:"))
                        {
                            if (fetchedName != null)
                            {
                                int check = fetchedName.IndexOfAny(new char[] { '{', '}', ':', '[', ']', '&', '*', '#', '?', '|', '-', '<', '>', '=', '!', '%', '@' });
                                string modifiedString;
                                if (check != -1)
                                {
                                    modifiedString = $"\"{fetchedName}\"";
                                }
                                else
                                {
                                    modifiedString = fetchedName;
                                }
                                newLine = "    Description: " + modifiedString;
                                sw.WriteLine(newLine);
                            }
                            else
                            {
                                sw.WriteLine(line);
                            }
                            checkForName = false;
                        }
                        else
                        {
                            sw.WriteLine(line);
                        }
                    });
                    number++;
                    int progressValue = number * 100 / count;
                    ((IProgress<int>)progressReporter).Report(progressValue);
                }
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        
    }
}
