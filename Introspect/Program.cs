using System;
using System.Linq;
using System.Reflection;
using OpenAI;

static void DumpType(Type? t)
{
    if (t == null) { Console.WriteLine("Type not found"); return; }
    Console.WriteLine($"Type: {t.FullName}");
    Console.WriteLine("Properties:");
    foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
    {
        Console.WriteLine($" - {p.PropertyType.FullName} {p.Name}");
    }
    Console.WriteLine("Methods:");
    foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
    {
        var args = string.Join(", ", m.GetParameters().Select(p => (p.ParameterType.FullName ?? p.ParameterType.Name) + " " + p.Name));
        Console.WriteLine($" - {(m.ReturnType.FullName ?? m.ReturnType.Name)} {m.Name}({args})");
    }
}

var asm = typeof(OpenAIClient).Assembly;
var clientResultType = typeof(System.ClientModel.ClientResult<>);
Console.WriteLine($"ClientResult`1 assembly: {clientResultType.Assembly.FullName}");
DumpType(clientResultType);
DumpType(asm.GetType("OpenAI.Responses.OpenAIResponse"));
DumpType(asm.GetType("OpenAI.Responses.OpenAIResponseContent"));
DumpType(asm.GetType("OpenAI.Responses.TextContent"));
