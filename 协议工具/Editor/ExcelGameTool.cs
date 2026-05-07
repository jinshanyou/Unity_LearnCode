using Excel;
using System;
using System.Collections;
using System.Data;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 商业级 Excel 自动化导表工具
/// </summary>
public class ExcelGameTool
{
    // 配置各种文件存放的绝对路径
    private static readonly string EXCEL_FOLDER = Path.Combine(Application.dataPath, "ArtRes/Excel");
    private static readonly string SCRIPT_SAVE_FOLDER = Path.Combine(Application.dataPath, "Scripts/ExcelDataInfo");
    
    // 🌟 商业级改动：二进制配置表必须存放在 Resources 下，后缀为 .bytes，以便于跨平台加载
    private static readonly string BINARY_SAVE_FOLDER = Path.Combine(Application.dataPath, "Resources/ExcelData");

    [MenuItem("GameTool/1. 生成 Excel 数据脚本", false, 1)]
    public static void GenerateScripts()
    {
        if (!Directory.Exists(EXCEL_FOLDER)) return;
        if (!Directory.Exists(SCRIPT_SAVE_FOLDER)) Directory.CreateDirectory(SCRIPT_SAVE_FOLDER);

        FileInfo[] files = new DirectoryInfo(EXCEL_FOLDER).GetFiles();
        
        for (int f = 0; f < files.Length; f++)
        {
            FileInfo file = files[f];
            if (file.Extension != ".xlsx" && file.Extension != ".xls" || file.Name.StartsWith("~$")) continue;

            // 显示进度条体验更好
            EditorUtility.DisplayProgressBar("生成脚本中", $"正在处理: {file.Name}", (float)f / files.Length);

            using (FileStream fs = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                IExcelDataReader excelReader = ExcelReaderFactory.CreateOpenXmlReader(fs);
                DataSet dataSet = excelReader.AsDataSet();

                foreach (DataTable table in dataSet.Tables)
                {
                    string scriptPath = Path.Combine(SCRIPT_SAVE_FOLDER, $"{table.TableName}.cs");
                    string code = GenerateClassCode(table);
                    File.WriteAllText(scriptPath, code, Encoding.UTF8); // 强制使用 UTF8 编码防止乱码
                }
            }
        }
        
        EditorUtility.ClearProgressBar();
        AssetDatabase.Refresh();
        Debug.Log("✅ 第一步完成：脚本生成成功！请等待 Unity 屏幕右下角编译转圈结束。");
    }

    [MenuItem("GameTool/2. 生成 Excel 二进制数据", false, 2)]
    public static void GenerateBinaryData()
    {
        if (!Directory.Exists(EXCEL_FOLDER)) return;
        if (!Directory.Exists(BINARY_SAVE_FOLDER)) Directory.CreateDirectory(BINARY_SAVE_FOLDER);

        FileInfo[] files = new DirectoryInfo(EXCEL_FOLDER).GetFiles();

        for (int f = 0; f < files.Length; f++)
        {
            FileInfo file = files[f];
            if (file.Extension != ".xlsx" && file.Extension != ".xls" || file.Name.StartsWith("~$")) continue;

            EditorUtility.DisplayProgressBar("生成二进制数据中", $"正在解析: {file.Name}", (float)f / files.Length);

            using (FileStream fs = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                IExcelDataReader excelReader = ExcelReaderFactory.CreateOpenXmlReader(fs);
                DataSet dataSet = excelReader.AsDataSet();

                foreach (DataTable table in dataSet.Tables)
                {
                    // 反射获取类型 (必须指定 Assembly-CSharp)
                    Type containerType = Type.GetType(table.TableName + "Container, Assembly-CSharp");
                    Type dataClassType = Type.GetType(table.TableName + ", Assembly-CSharp");

                    if (containerType == null || dataClassType == null)
                    {
                        Debug.LogWarning($"⚠️ 找不到类 {table.TableName}，跳过此表！(请先执行第一步并等待编译)");
                        continue;
                    }

                    object containerIns = Activator.CreateInstance(containerType);

                    // 🌟 商业级优化：直接强转为 IDictionary 接口，避开晦涩的 Invoke 反射调用
                    FieldInfo dicField = containerType.GetField("dataDic");
                    IDictionary dicObject = dicField.GetValue(containerIns) as IDictionary;

                    for (int j = 4; j < table.Rows.Count; j++) // 假设 0,1,2,3 是表头
                    {
                        DataRow row = table.Rows[j];
                        if (string.IsNullOrEmpty(row[0].ToString())) continue;

                        object dataIns = Activator.CreateInstance(dataClassType);

                        for (int k = 0; k < table.Columns.Count; k++)
                        {
                            string varName = table.Rows[0][k].ToString();
                            string varType = table.Rows[1][k].ToString();
                            string cellValue = row[k].ToString();

                            if (string.IsNullOrEmpty(varName)) continue;

                            FieldInfo fieldInfo = dataClassType.GetField(varName);
                            if(fieldInfo != null)
                            {
                                fieldInfo.SetValue(dataIns, ParseValue(varType, cellValue));
                            }
                        }

                        // 以第 0 列(ID)作为 Key，添加到字典
                        FieldInfo idField = dataClassType.GetField(table.Rows[0][0].ToString());
                        object keyId = idField.GetValue(dataIns);
                        
                        dicObject.Add(keyId, dataIns);
                    }

                    // 序列化存储为 .bytes 文件
                    string savePath = Path.Combine(BINARY_SAVE_FOLDER, $"{table.TableName}Container.bytes");
                    using (MemoryStream ms = new MemoryStream())
                    {
                        System.Runtime.Serialization.Formatters.Binary.BinaryFormatter bf = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter();
                        bf.Serialize(ms, containerIns);
                        File.WriteAllBytes(savePath, ms.ToArray()); // 此处未做加密，如需加密可自行添加异或逻辑
                    }
                }
            }
        }
        
        EditorUtility.ClearProgressBar();
        AssetDatabase.Refresh();
        Debug.Log("✅ 第二步完成：二进制配置表打包完毕，存入 Resources 目录！");
    }

    #region 辅助代码生成器
    // 🌟 商业级优化：使用 StringBuilder 拼接大量字符串，避免产生内存垃圾
    private static string GenerateClassCode(DataTable table)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("using System.Collections.Generic;");
        sb.AppendLine();
        
        // 生成数据实体类
        sb.AppendLine("[System.Serializable]");
        sb.AppendLine($"public class {table.TableName}");
        sb.AppendLine("{");
        
        DataRow nameRow = table.Rows[0];
        DataRow typeRow = table.Rows[1];
        for (int c = 0; c < table.Columns.Count; c++)
        {
            string varName = nameRow[c].ToString();
            string varType = typeRow[c].ToString();
            if (string.IsNullOrEmpty(varName) || string.IsNullOrEmpty(varType)) continue;
            sb.AppendLine($"    public {varType} {varName};");
        }
        sb.AppendLine("}");
        sb.AppendLine();

        // 生成容器类
        sb.AppendLine("[System.Serializable]");
        sb.AppendLine($"public class {table.TableName}Container");
        sb.AppendLine("{");
        sb.AppendLine($"    public Dictionary<int, {table.TableName}> dataDic = new Dictionary<int, {table.TableName}>();");
        sb.AppendLine("}");

        return sb.ToString();
    }

    private static object ParseValue(string varType, string cellValue)
    {
        try
        {
            switch (varType)
            {
                case "int": return string.IsNullOrEmpty(cellValue) ? 0 : int.Parse(cellValue);
                case "float": return string.IsNullOrEmpty(cellValue) ? 0f : float.Parse(cellValue);
                case "bool": return !string.IsNullOrEmpty(cellValue) && bool.Parse(cellValue);
                case "string": return cellValue;
                default: return null;
            }
        }
        catch
        {
            Debug.LogError($"解析类型转换失败，类型:{varType} 值:{cellValue}");
            return null;
        }
    }
    #endregion
}