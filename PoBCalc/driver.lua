-- Runs Path of Building (PoE 2) without its window and writes the numbers of each character file to POBCALC_OUT as
-- "key=value" lines, "v1." before the first file's keys, "v2." before the second's... After Path of Building's own
-- HeadlessWrapper.lua (MIT, Copyright (c) 2016 David Gowor; see LICENSE-PathOfBuilding.txt), which its releases do
-- not ship, so its few lines are here.
--
-- POBCALC_LIST names the files, one path a line: the character as the mod reads it from the game, then the same with
-- one thing changed (an item worn, a passive taken or refunded). A file names its class by its English name
-- (Build className) and leaves the tree's ids to this script: the class and, from the ascendancy passives taken, the
-- ascendancy are looked up in Path of Building's own tree, so the game's names never have to match its numbering.

local out = assert(io.open(POBCALC_OUT, "w"))
local function put(key, value) out:write(key, "=", (tostring(value):gsub("[\r\n]", " ")), "\n") out:flush() end

-- A headless run must not take Path of Building's first-run update.
local plainOpen = io.open
io.open = function(name, mode) if name == "first.run" then return nil end return plainOpen(name, mode) end

arg = arg or { }
dofile(POBCALC_DIR .. "/_SimpleGraphic.def.lua")
function GetVirtualScreenSize() return 1920, 1080 end
__callbackTable__ = { }
function runCallback(name, ...)
	if __callbackTable__[name] then return __callbackTable__[name](...)
	elseif __mainObject__ and __mainObject__[name] then return __mainObject__[name](__mainObject__, ...) end
end
local plainRequire = require
function require(name)
	if name == "lcurl.safe" then return end
	return plainRequire(name)
end
package.path = "./lua/?.lua;./lua/?/init.lua;" .. package.path
package.cpath = "./?.dll;" .. package.cpath

dofile("Launch.lua")
__mainObject__.continuousIntegrationMode = os.getenv("CI")
runCallback("OnInit")
runCallback("OnFrame")
if __mainObject__.promptMsg then put("error", __mainObject__.promptMsg) out:close() return end
put("version", latestTreeVersion or "?")

local function readFile(path)
	local file = assert(plainOpen(path, "r"))
	local text = file:read("*a")
	file:close()
	return text
end

-- The numbers said, and those a change is told by.
local keys = { "FullDPS", "CombinedDPS", "TotalDPS", "TotalDot", "Speed", "HitChance", "CritChance",
	"Life", "LifeUnreserved", "EnergyShield", "Mana", "ManaUnreserved", "Spirit", "SpiritUnreserved",
	"Armour", "Evasion", "EvadeChance", "DeflectChance", "PhysicalDamageReduction", "EffectiveBlockChance",
	"FireResist", "ColdResist", "LightningResist", "ChaosResist",
	"TotalEHP", "PhysicalMaximumHitTaken", "FireMaximumHitTaken", "ColdMaximumHitTaken",
	"LightningMaximumHitTaken", "ChaosMaximumHitTaken", "LifeRegenRecovery", "EffectiveMovementSpeedMod",
	"Str", "Dex", "Int", "ReqStr", "ReqDex", "ReqInt",
	"BleedDPS", "BleedChancePerHit", "PoisonDPS", "PoisonChancePerHit", "IgniteDPS", "IgniteChancePerHit" }

local tree = __mainObject__.main:LoadTree(latestTreeVersion)

-- The tree's class and ascendancy ids for a file: the class by name, the ascendancy by the ascendancy passives taken.
local function classIds(text)
	local className = text:match('className="([^"]*)"') or ""
	local classId, ascendId, ascendName = nil, 0, nil
	for id, class in pairs(tree.classes) do
		if class.name == className then classId = id end
	end
	for id in (text:match('nodes="([^"]*)"') or ""):gmatch("%d+") do
		local node = tree.nodes[tonumber(id)]
		if node and node.ascendancyName and not ascendName then ascendName = node.ascendancyName end
	end
	if classId and ascendName then
		for id, ascendancy in pairs(tree.classes[classId].classes or { }) do
			if ascendancy.name == ascendName then ascendId = id end
		end
	end
	return classId, ascendId, ascendName
end

-- Text as said: Path of Building's colour codes out, a line break a sentence, no tab or bar (the fields' separators).
local function plain(text) return (tostring(text or ""):gsub("%^x%x%x%x%x%x%x", ""):gsub("%^%d", ""):gsub("\n", ". "):gsub("[\t\r|]", " ")) end

local listOptions, listParts -- below

local function calc(text, prefix)
	local classId, ascendId, ascendName = classIds(text)
	if not classId then put(prefix .. "error", "unknown class") return end
	text = text:gsub('treeVersion="LATEST"', 'treeVersion="' .. latestTreeVersion .. '"')
	           :gsub('<Spec ', '<Spec classId="' .. classId .. '" ascendClassId="' .. ascendId .. '" ', 1)
	           :gsub('ascendClassName="None"', 'ascendClassName="' .. (ascendName or "None") .. '"', 1)
	__mainObject__.main:SetMode("BUILD", false, "", text)
	runCallback("OnFrame")
	local build = __mainObject__.main.modes["BUILD"]
	local output = build.calcsTab and build.calcsTab.mainOutput
	if not output then put(prefix .. "error", "no calculations") return end
	put(prefix .. "ok", 1)
	if ascendName then put(prefix .. "Ascendancy", ascendName) end
	for _, key in ipairs(keys) do
		if type(output[key]) == "number" then put(prefix .. key, output[key]) end
	end
	local group = build.skillsTab and build.skillsTab.socketGroupList and build.skillsTab.socketGroupList[build.mainSocketGroup]
	local skill = group and group.displaySkillList and group.displaySkillList[group.mainActiveSkill or 1]
	if skill and skill.activeEffect and skill.activeEffect.grantedEffect then
		local effect = skill.activeEffect
		put(prefix .. "MainSkill", effect.grantedEffect.name)
		local sets = effect.grantedEffect.statSets
		if sets and #sets > 1 and effect.statSet and sets[effect.statSet.index] then put(prefix .. "MainSkillPart", plain(sets[effect.statSet.index].label)) end
	end
	if prefix == "v1." then
		listOptions(build)
		listParts(build)
		-- The skills that build up stages, and the most they reach (Path of Building's stage box): "stages=game gem id<TAB>most".
		local env = build.calcsTab and build.calcsTab.mainEnv
		for _, active in ipairs(env and env.player and env.player.activeSkillList or { }) do
			local effect = active.activeEffect
			local gem = effect and effect.srcInstance and effect.srcInstance.gemData
			-- Judged as Path of Building judges it (CalcActiveSkill: a skill is multi-stage when this sum is above 0), the flag
			-- itself not kept on the skills listed here.
			if gem and gem.gameId and active.skillModList and effect.grantedEffect then
				local most = active.skillModList:Sum("BASE", active.skillCfg, "Multiplier:" .. effect.grantedEffect.name:gsub("%s+", "") .. "MaxStages")
				if most and most > 1 then put("stages", gem.gameId .. "\t" .. math.floor(most)) end
			end
		end
	end
end

-- The options of Path of Building's Configuration tab it shows for the first file's build (those its gear, passives and
-- skills make count, and those always shown), in the tab's order: "option=var<TAB>type<TAB>section<TAB>label<TAB>default<TAB>
-- val:label|val:label (a number's val after #) for a list<TAB>tooltip, when it is plain text". The mod's own (the act's penalty, the enemy's level and kind) and free text are left out.
local varList = require("Modules.ConfigOptions")
local ownOptions = { resistancePenalty = true, enemyLevel = true, enemyIsBoss = true, conditionEnemyRareOrUnique = true }
function listOptions(build)
	local tab = build.configTab
	if not tab or not tab.varControls then return end
	local section = ""
	for _, varData in ipairs(varList) do
		if varData.section then
			section = varData.section
		elseif varData.var and not ownOptions[varData.var] and varData.type ~= "text" and varData.type ~= nil then
			local control = tab.varControls[varData.var]
			local fine, shown = pcall(function() return control and control:GetProperty("shown") end)
			if fine and shown then
				local default = varData.defaultState
				local list = { }
				if varData.type == "list" and type(varData.list) == "table" then
					for _, entry in ipairs(varData.list) do list[#list + 1] = (type(entry.val) == "number" and "#" or "") .. plain(entry.val) .. ":" .. plain(entry.label) end
					local first = varData.list[varData.defaultIndex or 1]
					default = first and first.val
				end
				local label = type(varData.label) == "function" and "" or varData.label
				put("option", table.concat({ varData.var, varData.type, plain(section), plain(label), plain(default == nil and "" or default), table.concat(list, "|"),
					type(varData.tooltip) == "string" and plain(varData.tooltip) or "" }, "\t"))
			end
		end
	end
end

-- The parts of each skill that has more than one (Path of Building's stat sets: Perforate's Strikes, Drill, Blood Waves...),
-- for the first file's build: "parts=game gem id<TAB>granted effect id<TAB>label|label", the first the default. A file picks
-- one with <StatSetIndex grantedEffect=... index=.../> inside the gem.
function listParts(build)
	local seen = { }
	for _, group in ipairs(build.skillsTab and build.skillsTab.socketGroupList or { }) do
		for _, gem in ipairs(group.gemList or { }) do
			local data = gem.gemData
			local effect = data and data.grantedEffect
			local sets = effect and effect.statSets
			if sets and #sets > 1 and data.gameId and not seen[data.gameId] then
				seen[data.gameId] = true
				local labels = { }
				for i, set in ipairs(sets) do labels[#labels + 1] = plain(set.label or ("Part " .. i)) end
				put("parts", table.concat({ data.gameId, effect.id, table.concat(labels, "|") }, "\t"))
			end
		end
	end
end

local index = 0
for path in readFile(POBCALC_LIST):gmatch("[^\r\n]+") do
	index = index + 1
	local fine, err = pcall(calc, readFile(path), "v" .. index .. ".")
	if not fine then put("v" .. index .. ".error", err) end
end
put("ok", 1)
out:close()
