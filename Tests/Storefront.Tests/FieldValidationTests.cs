using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using OnlineShop.Storefront.Components.UI;
using Xunit;
namespace Storefront.Tests;
public sealed class FieldValidationTests
{
    [Fact]
    public async Task Text_and_select_mark_only_invalid_fields_and_clear_after_correction()
    {
        using var services = new ServiceCollection().AddLogging().AddSingleton<IJSRuntime,NoJs>().BuildServiceProvider();
        await using var renderer = new FormRenderer(services);
        var model = new Fields();
        await renderer.Mount(model);
        Assert.Equal(0,renderer.InvalidFields);
        await renderer.Submit();
        Assert.Equal(2,renderer.InvalidFields);
        await renderer.TypeName("A valid name");
        Assert.Equal("A valid name",model.Name);
        Assert.Equal(1,renderer.InvalidFields);
        model.Status="active";
        await renderer.Submit();
        Assert.Equal(0,renderer.InvalidFields);
    }
    public sealed class Fields {
        [Required] public string? Name {get;set;}
        [Required] public string? Status {get;set;}
    }
    private sealed class FormContent : ComponentBase {
        [Parameter] public Fields Model {get;set;} = default!;
        protected override void BuildRenderTree(RenderTreeBuilder b) {
            b.OpenComponent<SfForm>(0);b.AddAttribute(1,"Model",Model);
            b.AddAttribute(2,"ChildContent",(RenderFragment)(f=>{
                f.OpenComponent<SfTextField>(0);f.AddAttribute(1,"Label","Name");f.AddAttribute(2,"Value",Model.Name);
                f.AddAttribute(3,"ValueChanged",EventCallback.Factory.Create<string?>(this,v=>Model.Name=v));
                f.AddAttribute(4,"ValueExpression",(Expression<Func<string?>>)(()=>Model.Name));f.CloseComponent();
                f.OpenComponent<SfSelect>(5);f.AddAttribute(6,"Label","Status");f.AddAttribute(7,"Value",Model.Status);
                f.AddAttribute(8,"ValueChanged",EventCallback.Factory.Create<string?>(this,v=>Model.Status=v));
                f.AddAttribute(9,"ValueExpression",(Expression<Func<string?>>)(()=>Model.Status));
                f.AddAttribute(10,"Options",new SfOption[]{new("active","Active")});f.CloseComponent();
            }));b.CloseComponent();
        }
    }
#pragma warning disable BL0006
    private sealed class FormRenderer(IServiceProvider services) : Renderer(services,services.GetRequiredService<ILoggerFactory>()) {
        private int root;
        public override Dispatcher Dispatcher {get;}=Dispatcher.CreateDefault();
        protected override Task UpdateDisplayAsync(in RenderBatch batch)=>Task.CompletedTask;
        protected override void HandleException(Exception exception)=>throw exception;
        public Task Mount(Fields model)=>Dispatcher.InvokeAsync(async()=>{
            root=AssignRootComponentId(InstantiateComponent(typeof(FormContent)));
            await RenderRootComponentAsync(root,ParameterView.FromDictionary(new Dictionary<string,object?>{["Model"]=model}));
        });
        private IEnumerable<RenderTreeFrame> Frames(int component){
            var frames=GetCurrentRenderTreeFrames(component);
            for(var i=0;i<frames.Count;i++){
                var f=frames.Array[i];yield return f;
                if(f.FrameType==RenderTreeFrameType.Component)foreach(var child in Frames(f.ComponentId))yield return child;
            }
        }
        public int InvalidFields=>Frames(root).Count(f=>f.FrameType==RenderTreeFrameType.Attribute&&f.AttributeName=="class"&&f.AttributeValue is string value&&value.Split(' ').Contains("invalid"));
        private Task Fire(string name,EventArgs args)=>Dispatcher.InvokeAsync(()=>DispatchEventAsync(Frames(root).First(f=>f.FrameType==RenderTreeFrameType.Attribute&&f.AttributeName==name&&f.AttributeEventHandlerId!=0).AttributeEventHandlerId,null,args));
        public Task Submit()=>Fire("onsubmit",EventArgs.Empty);
        public Task TypeName(string value)=>Fire("oninput",new ChangeEventArgs{Value=value});
    }
#pragma warning restore BL0006
    private sealed class NoJs:IJSRuntime {
        public ValueTask<T> InvokeAsync<T>(string identifier,object?[]? args)=>ValueTask.FromResult(default(T)!);
        public ValueTask<T> InvokeAsync<T>(string identifier,CancellationToken token,object?[]? args)=>InvokeAsync<T>(identifier,args);
    }
}
