using System;

namespace BodyCheck;

/// <summary>
/// Runs .NET's pending finalizers on the main thread, at moments when a finalizer that runs on .NET's own finalizer
/// thread could race Godot. Call <see cref="RunPending"/> before quitting, before a scene builds what it loads, and after a test frees a world.
/// </summary>
/// <remarks>
/// A finalizer can release a Godot object's handle while Godot uses the same handle. At exit, that can crash Godot
/// (godotengine/godot#89188). While a scene loads resources that have C# scripts, Godot can find the handle of a cached
/// resource already released, and logs <c>Handle is not initialized</c>. The scene that a scene replaces leaves enough
/// garbage to make that likely.
/// </remarks>
internal static class Finalizers
{
    /// <summary>Collects the garbage, and waits until every finalizer that the collection queued has run.</summary>
    public static void RunPending()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }
}
