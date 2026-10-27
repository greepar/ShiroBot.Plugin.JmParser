using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ShiroBot.JmParser.Service;
using ShiroBot.SDK.Abstractions;
using ShiroBot.SDK.Models;
using ShiroBot.SDK.Plugin;

namespace ShiroBot.JmParser.Tests;

[TestClass]
public sealed class ReplyDownloadTests
{
    private static MessageEvent Message(string text = "dl", string group = "g", string instance = "one") => new()
    {
        Platform = "qq", InstanceId = instance, SelfId = "bot", MessageId = "reply",
        Channel = Channel.Group(group), Sender = new User("user"), Segments = [new TextSegment(text)]
    };

    [TestMethod]
    public async Task RepliesAreScopedRepeatableAndDisposed()
    {
        ReplyMessageHandler? callback = null;
        var subscription = DispatchProxy.Create<IReplySubscription, DownloadProxy>();
        var disposed = false;
        ((DownloadProxy)(object)subscription).Call = (_, _) => { disposed = true; return null; };
        var messages = DispatchProxy.Create<IMessageContext, DownloadProxy>();
        ((DownloadProxy)(object)messages).Call = (method, args) =>
        {
            Assert.AreEqual("SubscribeReply", method.Name);
            Assert.AreEqual("voice", ((MessageReference)args![0]!).MessageId);
            callback = (ReplyMessageHandler)args[2]!;
            Assert.AreEqual(false, args[3]);
            return subscription;
        };
        var count = 0;
        using var downloads = new ReplyDownloadSubscriptions();
        downloads.Register(messages, Message(), "voice", TimeSpan.FromMinutes(1), _ => { count++; return Task.CompletedTask; });
        await callback!(Message("hello"));
        await callback(Message(group: "other"));
        await callback(Message(instance: "two"));
        Assert.AreEqual(0, count);
        await callback(Message(" DL "));
        await callback(Message());
        Assert.AreEqual(2, count);
        downloads.Dispose();
        Assert.IsTrue(disposed);
        await callback(Message());
        Assert.AreEqual(2, count);
    }

    [TestMethod]
    public async Task PdfUploadChecksCurrentReplyUserAndMissingCache()
    {
        var admin = false;
        var sends = new List<object?>();
        var messages = DispatchProxy.Create<IMessageContext, DownloadProxy>();
        ((DownloadProxy)(object)messages).Call = (_, args) =>
        {
            sends.Add(args![1]);
            return Task.FromResult(new SentMessage("sent"));
        };
        var context = DispatchProxy.Create<IBotContext, DownloadProxy>();
        ((DownloadProxy)(object)context).Call = (method, args) => method.Name switch
        {
            "get_Message" => messages,
            "IsAdmin" => (string)args![0]! == "user" && admin,
            _ => throw new NotSupportedException(method.Name)
        };
        var plugin = new JmParserPlugin();
        typeof(PluginBase).GetProperty("Context", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(plugin, context);
        var method = typeof(JmParserPlugin).GetMethod("UploadPdfReplyAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var path = Path.GetTempFileName();
        var result = new PdfBuildResult(path, "test.pdf", null, "test", 1, null, null);
        Task Upload() => (Task)method.Invoke(plugin, [Message(), result])!;
        try
        {
            await Upload();
            Assert.IsTrue(sends.Last()!.ToString()!.Contains("管理员"));
            Assert.IsFalse(sends.Any(IsFile));
            admin = true;
            await Upload();
            Assert.IsTrue(IsFile(sends.Last()));
            File.Delete(path);
            await Upload();
            Assert.IsTrue(sends.Last()!.ToString()!.Contains("过期"));
            admin = false;
            await Upload();
            Assert.IsTrue(sends.Last()!.ToString()!.Contains("管理员"));
        }
        finally { File.Delete(path); }
    }

    private static bool IsFile(object? value) => value is FileSegment
        || value is IEnumerable<MessageSegment> segments && segments.Any(s => s is FileSegment);
}

public class DownloadProxy : DispatchProxy
{
    public Func<MethodInfo, object?[]?, object?> Call { get; set; } = null!;
    protected override object? Invoke(MethodInfo? method, object?[]? args) => Call(method!, args);
}
