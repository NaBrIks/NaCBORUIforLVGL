// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
#include "update_program.hpp"
#include "cbor_reader.hpp"
#include <cstring>
namespace lvgl_cbor::detail
{
	namespace
	{
		struct Executor {
			DataRegistry &data;
			const FormatRegistry &local;
			const FormatRegistry *project;
			std::string &error;
			std::set<std::string> *dependencies{};
			size_t nodes{};
			bool validating() const
			{
				return dependencies != nullptr;
			}

			BindingValue fail(const char *message)
			{
				error = message; return {};
			}

			bool read_value(const CborValue &cursor, DataValue &out)
			{
				auto end = cursor;
				if(cbor_value_advance(&end) != CborNoError) { error = "update_truncated"; return false; }

				const auto *begin = cbor_value_get_next_byte(&cursor);
				return decode_data_value(begin, size_t(cbor_value_get_next_byte(&end) - begin), out, error);
			}

			const FormatProgram *format(const std::string &reference)
			{
				if(reference.compare(0, 7, "screen:") == 0) return local.find(reference.substr(7));

				if(project && reference.compare(0, 8, "project:") == 0) return project->find(reference.substr(8));

				return nullptr;
			}

			bool selector(CborValue cursor, size_t arguments, size_t depth = 0)
			{
				if(depth > binding_contract::expressionDepth || !cbor_value_is_array(&cursor)) return false;

				size_t count; CborValue it;
				if(cbor_value_get_array_length(&cursor, &count) != CborNoError ||
				    cbor_value_enter_container(&cursor, &it) != CborNoError) return false;

				int64_t opcode;
				if(!integer(it, opcode) || cbor_value_advance(&it) != CborNoError) return false;

				if(opcode == 0 && count == 2)
				{
					char ref[80]; if(!text(it, ref, sizeof(ref))) return false;

					const auto *definition = format(ref);
					return definition && definition->arguments <= arguments;
				}

				// select is operator 9 in binding-api-v1, opcode 19.
				if(opcode != 19 || count != 4 || cbor_value_advance(&it) != CborNoError) return false;

				if(!selector(it, arguments, depth + 1) || cbor_value_advance(&it) != CborNoError) return false;

				return selector(it, arguments, depth + 1);
			}

			BindingValue run(CborValue cursor, size_t depth = 1)
			{
				if(depth > binding_contract::expressionDepth + 2 || ++nodes > binding_contract::expressionNodes * 2)
					return fail("update_expression_limit");

				size_t count; CborValue it; int64_t opcode;
				if(!cbor_value_is_array(&cursor) || cbor_value_get_array_length(&cursor, &count) != CborNoError ||
				    !count || count > binding_contract::arrayItems + 1 || cbor_value_enter_container(&cursor,
				    &it) != CborNoError ||
				    !integer(it, opcode) || cbor_value_advance(&it) != CborNoError) return fail("update_command");

				--count;
				if(opcode == 0)
				{
					DataValue literal;
					if(count != 1 || !read_value(it, literal)) return fail("update_literal");

					return {true, std::move(literal)};
				}

				if(opcode == 1)
				{
					char name[64]; DataValue path_value; DataPath path;
					if(count != 2 || !text(it, name,
					    sizeof(name)) || !name[0] || cbor_value_advance(&it) != CborNoError ||
					    !read_value(it, path_value) || !binding_path(path_value, path, error))
						return fail("update_source");

					const auto *source = data.source(name);
					if(!source || !data_schema_path(source->schema, path)) return fail("update_source_path");

					if(validating()) { dependencies->insert(name); return {}; }

					const auto *value = data.read(name, path);
					return value ? BindingValue{true, *value} : BindingValue{};
				}

				if(opcode == 2 || opcode == 3)
				{
					if(opcode == 3 && count > binding_contract::objectFields) return fail("update_object_limit");

					DataValue::Array array; DataValue::Object object; bool known = true;
					for(size_t index = 0; index < count; ++index)
					{
						CborValue child = it; char name[64]{};
						if(opcode == 3)
						{
							size_t pair_size;
							if(!cbor_value_is_array(&it) || cbor_value_get_array_length(&it,
							    &pair_size) != CborNoError || pair_size != 2 ||
							    cbor_value_enter_container(&it, &child) != CborNoError || !text(child, name,
							    sizeof(name)) ||
							    cbor_value_advance(&child) != CborNoError || object.count(name))
								return fail("update_object_field");
						}

						auto value = run(child, depth + 1); if(!error.empty()) return {};

						known = known && value.known;
						if(opcode == 3) object.emplace(name, std::move(value.value));
						else if(!validating()) array.push_back(std::move(value.value));

						if(cbor_value_advance(&it) != CborNoError) return fail("update_truncated");
					}
					if(validating() || !known) return {};

					return {true, opcode == 2 ? DataValue(std::move(array)) : DataValue(std::move(object))};
				}

				if(opcode == 5)
				{
					if(count != 2 || depth != 1) return fail("update_format_command");

					const auto selection = it;
					if(cbor_value_advance(&it) != CborNoError) return fail("update_format_arguments");

					if(validating())
					{
						CborValue first; size_t items; int64_t kind;
						if(!cbor_value_is_array(&it) || cbor_value_get_array_length(&it, &items) != CborNoError ||
						    items < 1 || items > 9 || cbor_value_enter_container(&it,
						    &first) != CborNoError || !integer(first, kind) || kind != 2 ||
						    !selector(selection, items - 1)) return fail("update_format_reference");

						run(selection, depth + 1); if(!error.empty()) return {};

						run(it, depth + 1); return {};
					}

					auto selected = run(selection, depth + 1); if(!error.empty()) return {};

					if(!selected.known) return {true, "--"};

					auto name = std::get_if<std::string>(&selected.value.value);
					const auto *definition = name ? format(*name) : nullptr;
					if(!definition) return fail("update_format_reference");

					auto values = run(it, depth + 1); if(!error.empty()) return {};

					const auto *arguments = values.known ? std::get_if<DataValue::Array>(&values.value.value) : nullptr;
					if(values.known && !arguments) return fail("update_format_arguments");

					std::string rendered;
					if(!definition->render(arguments, rendered, error)) return {};

					return {true, std::move(rendered)};
				}

				const auto operator_count = sizeof(binding_contract::operators) /
				    sizeof(binding_contract::operators[0]);
				if(opcode < 10 || size_t(opcode - 10) >= operator_count) return fail("update_opcode");

				const auto &operation = binding_contract::operators[opcode - 10];
				if(count < operation.min_args || count > operation.max_args) return fail("update_operator_arity");

				const auto arguments = it;
				if(validating())
				{
					for(size_t index = 0; index < count; ++index)
					{
						run(it, depth + 1); if(!error.empty()) return {};

						if(cbor_value_advance(&it) != CborNoError) return fail("update_truncated");
					}
					return {};
				}

				auto argument_at = [&](size_t index) {
						auto argument = arguments;
						while(index--)
							if(cbor_value_advance(&argument) != CborNoError) return fail("update_truncated");

						return run(argument, depth + 1);
					};
				return evaluate_operation(operation.name, count, BindingArguments(argument_at), error);
			}

		};
	}
	bool UpdateProgram::load(const CborValue &cursor, DataRegistry &data, const FormatRegistry &local,
	    const FormatRegistry *project, std::set<std::string> &dependencies, std::string &error)
	{
		error.clear();
		std::set<std::string> next_dependencies;
		auto end = cursor;
		if(!bounded_cbor(end)) { error = "update_packet"; return false; }

		const auto *begin = cbor_value_get_next_byte(&cursor);
		const auto length = size_t(cbor_value_get_next_byte(&end) - begin);
		if(length > 16384) { error = "update_bytes"; return false; }

		Executor executor{data, local, project, error, &next_dependencies};
		executor.run(cursor);
		if(!error.empty()) return false;

		bytes.assign(begin, begin + length); dependencies = std::move(next_dependencies); return true;
	}

	BindingValue UpdateProgram::evaluate(DataRegistry &data, const FormatRegistry &local,
	    const FormatRegistry *project, std::string &error) const
	{
		error.clear();
		CborParser parser; CborValue cursor;
		if(bytes.empty() || cbor_parser_init(bytes.data(), bytes.size(), 0, &parser, &cursor) != CborNoError)
		{
			error = "update_packet"; return {};
		}

		Executor executor{data, local, project, error}; return executor.run(cursor);
	}

}
