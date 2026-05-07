using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using UnityEngine;
using UnityEngine.UIElements;

public class GenerateCSharp
{
    private string SAVE_PATH = Application.dataPath + "/Scripts/Protocol";

    public void GenerateEnum(XmlNodeList nodeList)
    {
        foreach (XmlNode node in nodeList)
        {
            StringBuilder fieldStr = new StringBuilder("");
            string namespaceStr = node.Attributes["namespace"].Value;
            string enumNameStr = node.Attributes["name"].Value;
            XmlNodeList enumFields = node.SelectNodes("field");
            foreach (XmlNode field in enumFields)
            {
                fieldStr.Append($"\t\t{field.Attributes["name"].Value}");
                if (field.InnerText != "")
                {
                    fieldStr.Append($" = {field.InnerText}");
                }
                fieldStr.Append(",\r\n");
            }
            StringBuilder enumStr = new StringBuilder(
$@"namespace {namespaceStr}
{{
    public enum {enumNameStr}
    {{
{fieldStr}
    }}
}}");

            // 🌟 优化：规范路径拼接
            string path = Path.Combine(SAVE_PATH, namespaceStr, "Enum");
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            // 写入 C# 文件
            string finalFilePath = Path.Combine(path, $"{enumNameStr}.cs");
            File.WriteAllText(finalFilePath, enumStr.ToString(), Encoding.UTF8);

            Debug.Log($"生成枚举脚本成功: {finalFilePath}");
        }
    }


    public void GenerateClass(XmlNodeList nodeList)
    {
        foreach (XmlNode node in nodeList)
        {
            string namespaceStr = node.Attributes["namespace"].Value;
            string classNameStr = node.Attributes["name"].Value;
            XmlNodeList dataFields = node.SelectNodes("field");

            StringBuilder enumStr = new StringBuilder(
$@"using System.Collections.Generic;
using System.Text;

namespace {namespaceStr}
{{
    public class {classNameStr} : BaseData
    {{
{GetFieldString(dataFields)}
        public override int GetBytesLength()
        {{
            int num = 0;
{GetBytesLengthString(dataFields)}
            return num;
        }}
        public override byte[] Writing()
        {{
            int index = 0;
            byte[] bytes = new byte[GetBytesLength()];
{GetWritingString(dataFields)}
            return bytes;
        }}
        public override void Reading(byte[] bytes , ref int index)
        {{
{GetReadingString(dataFields)}
        }}
    }}
}}");



            string path = Path.Combine(SAVE_PATH, namespaceStr, "Data");
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            // 写入 C# 文件
            string finalFilePath = Path.Combine(path, $"{classNameStr}.cs");
            File.WriteAllText(finalFilePath, enumStr.ToString(), Encoding.UTF8);

            Debug.Log($"生成枚举脚本成功: {finalFilePath}");
        }
    }

    public void GenerateMsg(XmlNodeList nodeList)
    {
        foreach (XmlNode node in nodeList)
        {
            string namespaceStr = node.Attributes["namespace"].Value;
            string classNameStr = node.Attributes["name"].Value;
            string id = node.Attributes["id"].Value;
            XmlNodeList dataFields = node.SelectNodes("field");

            StringBuilder enumStr = new StringBuilder(
$@"using System.Collections.Generic;
using System.Text;

namespace {namespaceStr}
{{
    [NetMsgID({id})]
    public class {classNameStr} : SendData
    {{
{GetFieldString(dataFields)}
        public override int GetId()
        {{
            return {id};
        }}
        public override int GetBytesLength()
        {{
            int num = 8;//消息体id和消息体长度
{GetBytesLengthString(dataFields)}
            return num;
        }}
        public override byte[] Writing()
        {{
            int index = 0;
            byte[] bytes = new byte[GetBytesLength()];
            WriteInt(bytes , GetId() , ref index);
            WriteInt(bytes, GetBytesLength() - 8, ref index);
{GetWritingString(dataFields)}
            return bytes;
        }}
        public override void Reading(byte[] bytes , ref int index)
        {{
{GetReadingString(dataFields)}
        }}
    }}
}}");
            string path = Path.Combine(SAVE_PATH, namespaceStr, "Msg");
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            // 写入 C# 文件
            string finalFilePath = Path.Combine(path, $"{classNameStr}.cs");
            File.WriteAllText(finalFilePath, enumStr.ToString(), Encoding.UTF8);

            Debug.Log($"生成消息脚本成功: {finalFilePath}");
            // ================= 2. 生成业务逻辑 Handler 类（文件防覆盖！） =================
            // 建议把 Handler 生成在游戏逻辑的目录，而不是协议层目录
            StringBuilder handlerStr = new StringBuilder(
$@"using UnityEngine;
namespace {namespaceStr}
{{
    [NetMsgID({id})]
    public class {classNameStr}Handler : BaseHandler<{classNameStr}>
    {{
        // 注意：这里的代码只会在第一次生成，后续重新生成协议时不会覆盖此处的逻辑修改！
        protected override void HandleMsg({classNameStr} msg)
        {{
            Debug.Log(""接收到网络消息: "" + msg.GetType().Name);
            // TODO: 在这里编写实际的业务逻辑处理
            
        }}    
    }}
}}");
            // 你可以把Handler和Msg生成在同一个文件夹下，也可以单独弄个 "Handler" 文件夹，这里以单独 Handler 文件夹为例
            string handlerPath = Path.Combine(SAVE_PATH, namespaceStr, "Handler");
            if (!Directory.Exists(handlerPath)) Directory.CreateDirectory(handlerPath);

            string handlerFilePath = Path.Combine(handlerPath, $"{classNameStr}Handler.cs");
            // ★ 核心防覆盖逻辑：如果文件系统里已经存在这个 Handler 了，就别在覆盖它了！
            if (!File.Exists(handlerFilePath))
            {
                File.WriteAllText(handlerFilePath, handlerStr.ToString(), Encoding.UTF8);
                Debug.Log($"[创建模板] 首次生成 Handler 脚本成功: {handlerFilePath}");
            }
            else
            {
                // 文件已存在，什么都不做，保护手写逻辑
                Debug.Log($"[安全跳过] Handler 已存在，免受覆盖: {handlerFilePath}");
            }


        }
    }

    private string GetFieldString(XmlNodeList fields)
    {
        StringBuilder fieldStr = new StringBuilder("");
        foreach (XmlNode field in fields)
        {
            string type = field.Attributes["type"].Value;
            string fieldName = field.Attributes["name"].Value;
            if (type == "list")
            {
                string T = field.Attributes["T"].Value;
                fieldStr.Append($"\t\tpublic List<{T}> {fieldName};\r\n");
            }
            else if (type == "array")
            {
                string data = field.Attributes["data"].Value;
                fieldStr.Append($"\t\tpublic {data}[] {fieldName};\r\n");
            }
            else if (type == "dic")
            {
                string TKey = field.Attributes["TKey"].Value;
                string TValue = field.Attributes["TValue"].Value;
                fieldStr.Append($"\t\tpublic Dictionary<{TKey},{TValue}> {fieldName};\r\n");
            }
            else
            {
                fieldStr.Append($"\t\tpublic {type} {fieldName};\r\n");
            }
        }
        return fieldStr.ToString();
    }
    private string GetBytesLengthString(XmlNodeList fields)
    {
        StringBuilder Length = new StringBuilder("");
        foreach (XmlNode field in fields)
        {
            string type = field.Attributes["type"].Value;
            string fieldName = field.Attributes["name"].Value;
            if (type == "list")
            {
                string T = field.Attributes["T"].Value;
                Length.Append($@"
            num += 4;
            for (int i = 0; i < {fieldName}.Count; i++)
            {{
                num += {GetTypeByteLengthString(T, $"{fieldName}[i]")};
            }}");
            }
            else if (type == "array")
            {
                string data = field.Attributes["data"].Value;
                Length.Append($@"
            num += 4;
            for (int i = 0; i < {fieldName}.Length; i++)
            {{
                num += {GetTypeByteLengthString(data, $"{fieldName}[i]")};
            }}");
            }
            else if (type == "dic")
            {
                string TKey = field.Attributes["TKey"].Value;
                string TValue = field.Attributes["TValue"].Value;
                Length.Append($@"
            num += 4;
            foreach (var dic in {fieldName})
            {{
                num += {GetTypeByteLengthString(TKey, "dic.Key")};
                num += {GetTypeByteLengthString(TValue, "dic.Value")};
            }}");
            }
            else
            {
                Length.Append($@"
            num += {GetTypeByteLengthString(type, fieldName)};");
            }
        }
        return Length.ToString();
    }

    private string GetWritingString(XmlNodeList fields)
    {
        StringBuilder WritingStr = new StringBuilder("");
        foreach (XmlNode field in fields)
        {
            string type = field.Attributes["type"].Value;
            string fieldName = field.Attributes["name"].Value;
            if (type == "list")
            {
                string T = field.Attributes["T"].Value;
                WritingStr.Append($@"
            if ({fieldName} == null)
            {{
                WriteInt(bytes, 0, ref index); // null则向流中写入数量为0
            }}
            else
            {{
                WriteInt(bytes , {fieldName}.Count , ref index);
                for (int i = 0 ; i < {fieldName}.Count ; i++)
                {{
                    {GetWriteMethod(T)}(bytes , {fieldName}[i] , ref index);                   
                }}
            }}");
            }
            else if (type == "array")
            {
                string data = field.Attributes["data"].Value;
                WritingStr.Append($@"
            if ({fieldName} == null)
            {{
                WriteInt(bytes, 0, ref index);
            }}
            else
            {{
                WriteInt(bytes , {fieldName}.Length , ref index);
                for (int i = 0 ; i < {fieldName}.Length ; i++)
                {{
                    {GetWriteMethod(data)}(bytes , {fieldName}[i] , ref index);                   
                }}
            }}");
            }
            else if (type == "dic")
            {
                string TKey = field.Attributes["TKey"].Value;
                string TValue = field.Attributes["TValue"].Value;
                WritingStr.Append($@"
            if ({fieldName} == null)
            {{
                WriteInt(bytes, 0, ref index);
            }}
            else
            {{
                WriteInt(bytes , {fieldName}.Count , ref index);      
                foreach (var item in {fieldName})
                {{
                    {GetWriteMethod(TKey)}(bytes , item.Key , ref index);                   
                    {GetWriteMethod(TValue)}(bytes , item.Value , ref index);   
                }}
            }}");
            }
            else if (type == "enum")
            {
                WritingStr.Append($@"
            WriteInt(bytes , (int){fieldName} , ref index);");
            }
            else
            {
                WritingStr.Append($@"
            {GetWriteMethod(type)}(bytes , {fieldName} , ref index);");
            }
        }
        return WritingStr.ToString();
    }

    // 新增一个辅助方法：根据类型和变量名，返回获取长度的C#代码段
    private string GetTypeByteLengthString(string type, string varName)
    {
        switch (type.ToLower())
        {
            // 基础类型，固定写死字节长度
            case "int":
            case "uint":
                case "float":
                case "enum":
                    return "4";
                case "short":
                case "ushort":
                    return "2";
                case "long":
                case "ulong":
                case "double":
                    return "8";
                case "byte":
                case "sbyte":
                case "bool":
                    return "1";
                // 字符串类型，由于长度不固定，需要转换成字节求长度。一般为了反序列化，会在字符串前面加上4字节的长度占位
                case "string":
                    return $"4 + ({varName} == null ? 0 : Encoding.UTF8.GetByteCount({varName}))";
                // 核心：自定义的特殊类型。只要它们也生成了类，且继承了BaseData，直接调用它们自身的 GetBytesLength() 即可
                default:
                    return $"{varName} == null ? 0 : {varName}.GetBytesLength()";
        }
    }

    private string GetWriteMethod(string type)
    {
        switch (type.ToLower())
        {
            // 基础类型，固定写死字节长度
            case "int":
                return "WriteInt";
            case "uint":
                return "WriteUint";
            case "float":
                return "WriteFloat";
            case "short":
                return "WriteShort";
            case "ushort":
                return "WriteUshort";
            case "long":
                return "WriteLong";
            case "ulong":
                return "WriteUlong";
            case "double":
                return "WriteDouble";
            case "byte":
                return "WriteByte";
            case "sbyte":
                return "WriteSbyte";
            case "bool":
                return "WriteBool";
            case "string":
                return "WriteString";
            default:
                return $"WriteData<{type}>";
                // 在调用处拼装：WriteData<PlayerData>(bytes, fieldName, ref index);
        }
    }

    private string GetReadingString(XmlNodeList fields)
    {
        StringBuilder ReadingStr = new StringBuilder("");
        foreach (XmlNode field in fields)
        {
            string type = field.Attributes["type"].Value;
            string fieldName = field.Attributes["name"].Value;
            if (type == "list")
            {
                string T = field.Attributes["T"].Value;
                ReadingStr.Append($@"
            {fieldName} = new List<{T}>();
            int listCount = ReadInt(bytes , ref index);
            for (int i = 0 ; i < listCount ; i++)
            {{
                {fieldName}.Add({GetReadMethod(T)});
            }}");
            }
            else if (type == "array")
            {
                string data = field.Attributes["data"].Value;
                ReadingStr.Append($@"
            int arrayLength = ReadInt(bytes , ref index);
            {fieldName} = new {data}[arrayLength];
            for (int i = 0 ; i < arrayLength ; i++)
            {{
                {fieldName}[i] = {GetReadMethod(data)};
            }}");
            }
            else if (type == "dic")
            {
                string TKey = field.Attributes["TKey"].Value;
                string TValue = field.Attributes["TValue"].Value;
                ReadingStr.Append($@"
            int dicCount = ReadInt(bytes , ref index);
            {fieldName} = new Dictionary<{TKey} , {TValue}>();
            for (int i = 0 ; i < dicCount ; i++)
            {{
                {fieldName}.Add({GetReadMethod(TKey)},{GetReadMethod(TValue)});
            }}");
            }
            else if (type == "enum")
            {
                string data = field.Attributes["data"].Value;
                ReadingStr.Append($@"
            {fieldName} = ({data}){GetReadMethod("int")};");
            }
            else
            {
                ReadingStr.Append($@"
            {fieldName} = {GetReadMethod(type)};");
            }
        }

        return ReadingStr.ToString();
    }
    private string GetReadMethod(string type)
    {
        switch (type.ToLower())
        {
            // 基础类型，固定写死字节长度
            case "int":
                return "ReadInt(bytes , ref index)";
            case "uint":
                return "ReadUint(bytes , ref index)";
            case "float":
                return "ReadFloat(bytes , ref index)";
            case "short":
                return "ReadShort(bytes , ref index)";
            case "ushort":
                return "ReadUshort(bytes , ref index)";
            case "long":
                return "ReadLong(bytes , ref index)";
            case "ulong":
                return "ReadUlong(bytes , ref index)";
            case "double":
                return "ReadDouble(bytes , ref index)";
            case "byte":
                return "ReadByte(bytes , ref index)";
            case "sbyte":
                return "ReadSbyte(bytes , ref index)";
            case "bool":
                return "ReadBool(bytes , ref index)";
            case "string":
                return "ReadString(bytes , ref index)";
            default:
                return $"ReadData<{type}>(bytes, ref index)";
        }
    }
}
