// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
#include "../../src/update_program.hpp"
#include "lvgl_cbor/contract.hpp"
#include "lvgl_cbor/screen_contract.hpp"
#include "lvgl_cbor/screen_runtime.hpp"
#include <cstdlib>
#include <cstdio>
#include <cstring>
using namespace lvgl_cbor;
using A = DataValue::Array;
using O = DataValue::Object;
static void check(bool ok, const char *message)
{
	if(!ok) { std::fprintf(stderr, "FAIL: %s\n", message); std::exit(1); }
}

static bool load_formats(FormatRegistry &registry, const std::vector<uint8_t> &program, std::string &error)
{
	check(program.size() < 256, "test format size");
	std::vector<uint8_t> bytes{0xa1, 0x61, 'f', 0x58, uint8_t(program.size())};
	bytes.insert(bytes.end(), program.begin(), program.end());
	CborParser parser; CborValue root;
	check(cbor_parser_init(bytes.data(), bytes.size(), 0, &parser, &root) == CborNoError, "parse format map");
	error.clear(); return registry.load(root, error);
}

static bool load_program(detail::UpdateProgram &program, const DataValue &wire, DataRegistry &data,
    const FormatRegistry &formats, std::string &error)
{
	const auto bytes = encode_data_value(wire); CborParser parser; CborValue root;
	check(cbor_parser_init(bytes.data(), bytes.size(), 0, &parser, &root) == CborNoError, "parse update");
	std::set<std::string> dependencies;
	error.clear(); return program.load(root, data, formats, nullptr, dependencies, error);
}

int main()
{
	std::string error;
	DataRegistry data; FormatRegistry formats;
	check(data.add_source({"pressure", DataSchema::number()}, error), error.c_str());
	check(data.publish("pressure", 235000, error), error.c_str()); data.flush();
	auto format = encode_data_value(A{"--", A{A{1, 0, .00001, 0, 0, nullptr, nullptr, 2, false}, A{0, " bar"}}});
	check(load_formats(formats, format, error), error.c_str());
	detail::UpdateProgram program;
	check(load_program(program, A{5, A{0, "screen:f"}, A{2, A{1, "pressure", A{}}}}, data, formats, error),
	    error.c_str());
	auto value = program.evaluate(data, formats, nullptr, error);
	check(error.empty() && value.known && value.value == DataValue("2.35 bar"), "integer numeric rendering");
	check(data.publish("pressure", 235000.0, error), error.c_str()); data.flush();
	value = program.evaluate(data, formats, nullptr, error);
	check(error.empty() && value.value == DataValue("2.35 bar"), "floating numeric rendering");
	check(data.invalidate("pressure", error), error.c_str()); data.flush();
	value = program.evaluate(data, formats, nullptr, error);
	check(value.known && value.value == DataValue("--"), "unknown fallback");
	for(const auto &bad : A{A{99}, A{0, 1, 2}, A{10}, A{5, A{0, "screen:missing"}, A{2}},
	                        A{19, A{0, true}, A{0, "ok"}, A{99}}})
	{
		detail::UpdateProgram rejected;
		check(!load_program(rejected, bad, data, formats, error),
		    "reject invalid opcode, arity, reference, unchosen branch");
	}
	check(!load_formats(formats, encode_data_value(A{"--", A{A{1, 0, 1, 0, -1, nullptr, nullptr, 2, false}}}), error),
	    "reject negative step");
	check(formats.find("f") != nullptr, "failed registry load retains valid definitions");
	check(load_program(program, A{19, A{0, true}, A{0, "safe"}, A{23, A{0, 1}, A{0, 0}}}, data, formats, error),
	    error.c_str());
	value = program.evaluate(data, formats, nullptr, error);
	check(error.empty() && value.value == DataValue("safe"), "lazy branch does not divide by zero");
	lv_init(); auto *display = lv_display_create(320, 240);
	for(bool compiled : {false, true})
	{
		DataRegistry registry;
		check(registry.add_source({"den", DataSchema::integer()}, error), error.c_str());
		check(registry.add_source({"other", DataSchema::text(32)}, error), error.c_str());
		check(registry.publish("den", 1, error) && registry.publish("other", "a", error), error.c_str());
		registry.flush();
		O screen{{"v", 3}, {"kind", "screen"}, {"id", "updates"}, {"name", "updates"}, {"abi", screen_contract_sha256},
			{"style_abi", contract_sha256}, {"size", A{320, 240}}, {"theme", false}, {"styles", A{}},
			{"root",
			 A{0, 0, A{A{1, "root"}, A{0, 1, A{DataValue(A{1, "value"})}}, A{0, 1, A{DataValue(A{1, "other"})}}}}}};
		if(compiled)
		{
			screen["updates_version"] = 1;
			screen["updates"] = A{O{{"node", "value"}, {"method", 256},
									  {"program",
									   A{19, A{10, A{1, "den", A{}}, A{0, 0}}, A{23, A{0, 1}, A{0, 0}}, A{0, "ok"}}}},
				                  O{{"node", "other"}, {"method", 256}, {"program", A{1, "other", A{}}}}};
		}
		else
		{
			screen["bindings_version"] = 1;
			screen["bindings"] = A{O{{"node", "value"}, {"method", 256}, {"value", O{{"op", "select"}, {"args", A{
																											O{{"op",
																												"eq"},
																												{"args",
																												 A{O{{
																													   "source",
																													   "den"}},
																												   O{{
																													   "literal",
																													   0}}}}},
																											O{{"op",
																												"div"},
																												{"args",
																												 A{O{{
																													   "literal",
																													   1}},
																												   O{{
																													   "literal",
																													   0}}}}},
																											O{{"literal",
																												"ok"}}}}}}},
				                   O{{"node", "other"}, {"method", 256}, {"value", O{{"source", "other"}}}}};
		}

		auto bytes = encode_data_value(screen); ScreenReply reply;
		ScreenRuntime runtime(nullptr, 0, {}, nullptr, ScreenStyleRetention::Release, nullptr, &registry);
		check(runtime.load(bytes.data(), bytes.size(), reply), reply.error);
		check(registry.publish("den", 0, error), error.c_str()); registry.flush();
		check(registry.snapshot_json().find("\"bindingErrors\":1") != std::string::npos,
		    "one affected evaluation fails");
		for(int i = 0; i < 20; ++i)
		{
			check(registry.publish("other", std::to_string(i), error), error.c_str()); registry.flush();
		}
		check(registry.snapshot_json().find("\"bindingErrors\":1") != std::string::npos,
		    "unrelated updates skip failing expression");
		runtime.request_update(); registry.flush();
		check(registry.snapshot_json().find("\"bindingErrors\":2") != std::string::npos,
		    "explicit refresh reevaluates all rules");
		check(registry.publish("den", 1, error), error.c_str()); registry.flush();
		check(std::strcmp(lv_label_get_text(runtime.find("value")), "ok") == 0, "recovery after invalid runtime value");
	}
	lv_display_delete(display); lv_deinit();
	std::puts(
		"PASS: cursor programs, malformed input, lazy conditions, numeric types, fallback, transactional registry, selective legacy/new updates, explicit refresh");
}
