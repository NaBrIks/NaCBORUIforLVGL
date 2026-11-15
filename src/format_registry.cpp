// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
#include "lvgl_cbor/format_registry.hpp"
#include "cbor_reader.hpp"
#include "number_format.hpp"
#include <algorithm>
#include <cmath>
namespace lvgl_cbor
{
	namespace
	{
		bool fail(std::string &error, const char *message)
		{
			error = message; return false;
		}

		bool numeric(const CborValue &v, double &out)
		{
			int64_t n;
			if(detail::integer(v, n)) out = double(n);
			else if(cbor_value_is_double(&v)) { if(cbor_value_get_double(&v, &out) != CborNoError) return false;}
			else if(cbor_value_is_float(&v))
			{
				float f; if(cbor_value_get_float(&v, &f) != CborNoError)
					return false;

				out = f;
			}
			else if(cbor_value_is_half_float(&v))
			{
				float f; if(cbor_value_get_half_float_as_float(&v, &f) != CborNoError)
					return false;

				out = f;
			}
			else return false;

			return std::isfinite(out);
		}

		bool string_value(const CborValue &v, std::string &out, size_t max)
		{
			size_t length;
			if(!cbor_value_is_text_string(&v) || !cbor_value_is_length_known(&v) ||
			    cbor_value_get_string_length(&v, &length) != CborNoError || length > max) return false;

			std::vector<char> buffer(length + 1);
			if(!detail::text(v, buffer.data(), buffer.size())) return false;

			out.assign(buffer.data(), length); return true;
		}

		bool parts(const CborValue &array, size_t expected, CborValue *values)
		{
			size_t count; CborValue it;
			if(!cbor_value_is_array(&array) || cbor_value_get_array_length(&array, &count) != CborNoError ||
			    count != expected || cbor_value_enter_container(&array, &it) != CborNoError) return false;

			for(size_t i = 0; i < count; ++i)
			{
				values[i] = it; if(cbor_value_advance(&it) != CborNoError) return false;
			}
			return cbor_value_at_end(&it);
		}

		bool execute(const std::vector<uint8_t> &bytes, const DataValue::Array *arguments,
		    bool validate, std::string &out, std::string &unknown, size_t &required, std::string &error)
		{
			CborParser parser; CborValue root, header[2], it;
			if(cbor_parser_init(bytes.data(), bytes.size(), 0, &parser, &root) != CborNoError ||
			    !parts(root, 2, header) || !string_value(header[0], unknown, 128)) return fail(error, "format_header");

			size_t count;
			if(!cbor_value_is_array(&header[1]) || cbor_value_get_array_length(&header[1], &count) != CborNoError ||
			    count == 0 || count > 32 || cbor_value_enter_container(&header[1], &it) != CborNoError)
				return fail(error, "format_parts");

			if(!validate && !arguments) { out = unknown; return true; }

			out.clear(); required = 0;
			for(size_t i = 0; i < count; ++i)
			{
				CborValue opcode_cursor, values[9]; int64_t opcode;
				if(!cbor_value_is_array(&it) || cbor_value_enter_container(&it, &opcode_cursor) != CborNoError ||
				    !detail::integer(opcode_cursor, opcode) || opcode < 0 || opcode > 2 ||
				    !parts(it, opcode == 1 ? 9 : 2, values)) return fail(error, "format_command");

				std::string rendered;
				if(opcode == 0)
				{
					if(!string_value(values[1], rendered, binding_contract::textBytes))
						return fail(error, "format_text");
				}
				else
				{
					int64_t index;
					if(!detail::integer(values[1], index) || index < 0 || index >= 8)
						return fail(error, "format_argument");

					required = std::max(required, size_t(index + 1));
					if(!validate && required > arguments->size()) return fail(error, "format_argument_missing");

					double scale = 1, offset = 0, step = 0, low = 0, high = 0; int64_t precision = -1;
					bool trim = false, clamp = false;
					if(opcode == 1)
					{
						clamp = !cbor_value_is_null(&values[5]);
						if(!numeric(values[2], scale) || !numeric(values[3], offset) || !numeric(values[4],
						    step) || step < 0 ||
						    (clamp && (!numeric(values[5], low) || !numeric(values[6], high) || low > high)) ||
						    (!clamp && !cbor_value_is_null(&values[6])) || !detail::integer(values[7],
						    precision) || precision < -1 || precision > 6 ||
						    !cbor_value_is_boolean(&values[8]) || cbor_value_get_boolean(&values[8],
						    &trim) != CborNoError)
							return fail(error, "format_numeric_parameters");
					}

					if(!validate)
					{
						const auto &value = (*arguments)[size_t(index)].value;
						if(opcode == 2)
						{
							if(auto text = std::get_if<std::string>(&value)) rendered = *text;
							else if(auto boolean = std::get_if<bool>(&value)) rendered = *boolean ? "true" : "false";
							else if(std::holds_alternative<std::monostate>(value)) rendered = "null";
							else if(auto integer = std::get_if<int64_t>(&value)) rendered = std::to_string(*integer);
							else if(auto number = std::get_if<double>(&value))
								rendered = detail::format_binding_number(*number, -1);
							else return fail(error, "format_scalar_required");
						}
						else
						{
							double number;
							if(auto integer = std::get_if<int64_t>(&value)) number = double(*integer);
							else if(auto decimal = std::get_if<double>(&value)) number = *decimal;
							else return fail(error, "format_number_required");

							number = number * scale + offset;
							if(!std::isfinite(number)) return fail(error, "format_nonfinite");

							if(step)
							{
								number = std::round(number / step) * step; if(!std::isfinite(number))
									return fail(error, "format_nonfinite");
							}

							if(clamp) number = std::max(low, std::min(high, number));

							rendered = detail::format_binding_number(number, int(precision));
							if(rendered.empty()) return fail(error, "format_number_range");

							if(trim && rendered.find('.') != std::string::npos &&
							    rendered.find_first_of("eE") == std::string::npos)
							{
								while(!rendered.empty() && rendered.back() == '0')
									rendered.pop_back();
								if(!rendered.empty() && rendered.back() == '.') rendered.pop_back();
							}
						}
					}
				}

				if(rendered.size() > binding_contract::textBytes - out.size())
					return fail(error, "format_output_limit");

				out += rendered;
				if(cbor_value_advance(&it) != CborNoError) return fail(error, "format_truncated");
			}
			return cbor_value_at_end(&it);
		}

	}
	bool FormatRegistry::load(const CborValue &map, std::string &error)
	{
		error.clear();
		size_t count; CborValue it;
		if(!cbor_value_is_map(&map) || cbor_value_get_map_length(&map, &count) != CborNoError || count > 32 ||
		    cbor_value_enter_container(&map, &it) != CborNoError) return fail(error, "format_registry");

		std::map<std::string, FormatProgram> next; size_t total = 0;
		for(size_t i = 0; i < count; ++i)
		{
			std::string name; FormatProgram program;
			if(!string_value(it, name,
			    63) || name.empty() || next.count(name) || cbor_value_advance(&it) != CborNoError)
				return fail(error, "format_name");

			size_t length;
			if(!cbor_value_is_byte_string(&it) || !cbor_value_is_length_known(&it) ||
			    cbor_value_get_string_length(&it, &length) != CborNoError || length == 0 || length > 16384 - total)
				return fail(error, "format_bytes");

			total += length; program.bytes.resize(length);
			if(cbor_value_copy_byte_string(&it, program.bytes.data(), &length, &it) != CborNoError)
				return fail(error, "format_bytes");

			CborParser parser; CborValue root;
			if(cbor_parser_init(program.bytes.data(), length, 0, &parser, &root) != CborNoError ||
			    !detail::bounded_cbor(root) || cbor_value_get_next_byte(&root) != program.bytes.data() + length)
				return fail(error, "format_packet");

			if(cbor_parser_init(program.bytes.data(), length, 0, &parser, &root) != CborNoError ||
			    cbor_value_validate(&root, CborValidateCompleteData | CborValidateUtf8) != CborNoError)
				return fail(error, "format_utf8");

			std::string ignored;
			if(!execute(program.bytes, nullptr, true, ignored, program.unknown, program.arguments, error)) return false;

			next.emplace(name, std::move(program));
		}
		if(!cbor_value_at_end(&it)) return fail(error, "format_registry_end");

		entries_ = std::move(next); return true;
	}

	const FormatProgram *FormatRegistry::find(const std::string &name) const
	{
		auto found = entries_.find(name); return found == entries_.end() ? nullptr : &found->second;
	}

	bool FormatProgram::render(const DataValue::Array *arguments, std::string &out, std::string &error) const
	{
		error.clear();
		std::string fallback; size_t required;
		return execute(bytes, arguments, false, out, fallback, required, error);
	}

}
