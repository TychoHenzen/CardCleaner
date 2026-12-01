@tool
extends EditorExportPlugin
## Applies ExportPolicy to every file an export visits.

const ExportPolicy := preload("res://addons/export_guard/export_policy.gd")

var _policy := ExportPolicy.new()


func _get_name() -> String:
	return "ExportGuard"


func _export_file(path: String, _type: String, _features: PackedStringArray) -> void:
	if _policy.decide(path) == ExportPolicy.SKIP:
		skip()
