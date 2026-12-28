@tool
## The gamepad button that accepts or cancels in the interface, by the standard of the gamepad's platform. Bind it in a
## mapping context instead of a [GUIDEInputJoyButton], which names a button by its position. With any [member joy_index],
## each connected gamepad uses the button for its own type.
class_name UiJoyButton
extends GUIDEInputJoyBase

const FormattingUtils := preload("res://addons/guide/ui/guide_formatting_utils.gd")

enum Role {
	ACCEPT = 0,
	CANCEL = 1,
}

@export var role: Role = Role.ACCEPT:
	set(value):
		if value == role:
			return
		role = value
		emit_changed()


## Returns the button for [param for_role] on a gamepad of type [param type], a [code]ControllerType[/code] of
## G.U.I.D.E's.
static func button_for(for_role: Role, type: FormattingUtils.ControllerType) -> JoyButton:
	# Godot names buttons by their position on an Xbox controller: A is at the bottom, and B at the right. Nintendo's
	# labels are the other way round, and its games accept with the button that is labelled A.
	var accepts_at_right := type == FormattingUtils.ControllerType.NINTENDO
	return JOY_BUTTON_B if (for_role == Role.ACCEPT) == accepts_at_right else JOY_BUTTON_A


func _begin_usage() -> void:
	_state.joy_button_state_changed.connect(_refresh)
	_refresh()


func _end_usage() -> void:
	_state.joy_button_state_changed.disconnect(_refresh)


func _refresh() -> void:
	_value.x = 0.0
	# The indices of the connected gamepads, and -1, which stands for any of them.
	var indices: Array = _state._joy_index_to_device_id.keys() if joy_index == -1 else [joy_index]
	for index: int in indices:
		if index != -1 and _state.is_joy_button_pressed(index, button_for(role, controller_type(index))):
			_value.x = 1.0


## Returns the type of the gamepad at [param index], or unknown for a negative index. G.U.I.D.E detects the type, so that
## the buttons always agree with the icons that it shows for them.
static func controller_type(index: int) -> FormattingUtils.ControllerType:
	# A virtual gamepad has a negative index and no type. G.U.I.D.E would return the first real gamepad's type.
	if index < 0:
		return FormattingUtils.ControllerType.UNKNOWN
	var input := GUIDEInputJoyButton.new()
	input.joy_index = index
	return FormattingUtils.effective_controller_type(input, GUIDEInputFormattingOptions.new())


func is_same_as(other: GUIDEInput) -> bool:
	return other is UiJoyButton and other.role == role and other.joy_index == joy_index


func _to_string() -> String:
	return "(UiJoyButton: role=" + str(role) + ", joy_index=" + str(joy_index) + ")"


func _editor_name() -> String:
	return "UI Joy Button"


func _editor_description() -> String:
	return "The gamepad button that accepts or cancels on the gamepad's platform."


func _native_value_type() -> GUIDEAction.GUIDEActionValueType:
	return GUIDEAction.GUIDEActionValueType.BOOL
