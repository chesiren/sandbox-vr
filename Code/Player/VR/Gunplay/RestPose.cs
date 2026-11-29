using Sandbox.Animation;

/// <summary>
/// Holds a skinned model in its bind pose with a reference pose graph, so procedural bone objects can move its
/// parts (slide, bolt, magazine, cylinder) without any of the model's sequences playing.
/// </summary>
public sealed class RestPose : Component
{
	[RequireComponent] public SkinnedModelRenderer Renderer { get; set; }

	// One graph per model, shared by every renderer using it. The cache is also what keeps it alive.
	static readonly Dictionary<Model, Graph> _graphs = new();

	protected override void OnEnabled()
	{
		if ( !Renderer.IsValid() || Renderer.Model is not { IsError: false } model )
			return;

		Renderer.UseAnimGraph = true;
		Renderer.Animation.Graph = GetGraph( model );
	}

	protected override void OnDisabled()
	{
		if ( Renderer.IsValid() && Renderer.Model is { } model && _graphs.TryGetValue( model, out var graph ) && Renderer.Animation.Graph == graph )
			Renderer.Animation.Graph = null;
	}

	static Graph GetGraph( Model model )
	{
		if ( _graphs.TryGetValue( model, out var graph ) )
			return graph;

		graph = Build( model );
		_graphs[model] = graph;
		return graph;
	}

	/// <summary>
	/// Builds a skeleton out of the model's own bones, so its reference pose is the model's bind pose.
	/// </summary>
	static Graph Build( Model model )
	{
		var skeleton = Skeleton.Builder;
		foreach ( var bone in model.Bones.AllBones )
		{
			// Model bones are relative to the model, skeleton bones to their parent
			var local = bone.Parent is null ? bone.LocalTransform : bone.Parent.LocalTransform.ToLocal( bone.LocalTransform );
			skeleton.AddBone( bone.Name, local, bone.Parent?.Name );
		}

		var builder = Graph.Builder.WithSkeleton( skeleton.Create( $"{model.Name}.rest.skel" ) );
		return builder.Create( builder.ReferencePose(), $"{model.Name} rest pose" );
	}
}
