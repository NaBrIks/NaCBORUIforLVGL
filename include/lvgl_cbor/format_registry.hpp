// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Oleg Kozhevnikov
#pragma once
#include "data_registry.hpp"
#include "cbor.h"
namespace lvgl_cbor
{
	struct FormatProgram {
		std::vector<uint8_t> bytes;
		std::string unknown;
		size_t arguments{};
		bool render(const DataValue::Array *, std::string &, std::string &) const;
	};
	class FormatRegistry
	{
	public:
		// Transactional replacement in the serialized UI context. Consumers request refresh explicitly.
		bool load(const CborValue &, std::string &);
		const FormatProgram *find(const std::string &) const;
	private:
		std::map<std::string, FormatProgram> entries_;
	};
}
