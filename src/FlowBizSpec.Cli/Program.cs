using System.Text;
using FlowBizSpec;
using FlowBizSpec.Cli;

Console.OutputEncoding = Encoding.UTF8;
CliApplication application = new(
    new FlowBizChecker(), new FlowBizGenerator(), Console.OpenStandardInput(), Console.Out, Console.Error);
return await application.RunAsync(args);
