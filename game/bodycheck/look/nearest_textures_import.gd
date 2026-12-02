@tool
## Sets nearest texture filtering on the materials embedded in an imported scene, so that its textures stay pixelated.
## Smoothed textures need hardware that the games of this look didn't have.
## It is the default import script for new scenes, set in `project.godot`.
## glTF's own filter settings don't survive the import, so this script is needed.
## It doesn't change a material saved in a file of its own. Such a material must set its own filter, and the import
## warns if it doesn't.
extends EditorScenePostImport



## Sets nearest filtering on the scene's materials, and returns the scene.
func _post_import(scene: Node) -> Object:
	_set_filters(scene)
	return scene


## Sets nearest filtering on each material that is part of the scene, in the node and its children. Warns about a saved
## material that doesn't use nearest filtering.
func _set_filters(node: Node) -> void:
	if node is MeshInstance3D and node.mesh != null:
		for i in node.mesh.get_surface_count():
			var material: Material = node.mesh.surface_get_material(i)
			# A material that is part of the scene has no resource path, so only it is set here.
			if material is BaseMaterial3D and material.resource_path.is_empty():
				material.texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST
			# A saved material is only borrowed by the scene, so a change wouldn't reach its file. The change would show
			# in the editor, which keeps the file loaded, but not in the game.
			elif material is BaseMaterial3D and material.texture_filter != BaseMaterial3D.TEXTURE_FILTER_NEAREST:
				push_warning("%s should set nearest filtering." % material.resource_path)
	for child in node.get_children():
		_set_filters(child)
