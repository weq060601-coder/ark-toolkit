local CVARS = { "r.fog", "r.volumetricCloud" }
local controllers = {}
local lastError
local markerPath, markedMap, markedState, nextReport, markerError
local hasAuthority

local function log(message)
    print("[ASA-ClearWeather] " .. message .. "\n")
end

local function valid(object)
    return object ~= nil and object:IsValid()
end

local function applySettings(controller)
    local kismet = StaticFindObject("/Script/Engine.Default__KismetSystemLibrary")
    local get = StaticFindObject("/Script/Engine.KismetSystemLibrary:GetConsoleVariableIntValue")
    local exec = StaticFindObject("/Script/Engine.KismetSystemLibrary:ExecuteConsoleCommand")
    if not (valid(kismet) and valid(get) and valid(exec)) then
        error("Kismet console functions unavailable")
    end

    for _, cvar in ipairs(CVARS) do
        local before = get(kismet, cvar)
        if before ~= 0 then
            exec(kismet, controller, cvar .. " 0", nil)
        end
        local after = get(kismet, cvar)
        log(string.format("%s %s -> %s%s", cvar, tostring(before), tostring(after),
            after == 0 and "" or " (could not disable)"))
    end
end

local function gameplayWorld(controller)
    local world = controller:GetFullName():match("^%S+ (.-):PersistentLevel%.")
    if not world or world:lower():find("mainmenu", 1, true) then return end
    local player = controller.Player
    if not valid(player) or not player:GetFullName():match("^%S*LocalPlayer ") then return end
    local pawn = controller.Pawn
    if not valid(pawn) or pawn:GetFullName():match("^%S*Spectator") then return end
    return world
end

local function checkControllers()
    local activeController, activeWorld
    for address, state in pairs(controllers) do
        local controller = state.controller
        if not valid(controller) then
            controllers[address] = nil
        else
            local world = gameplayWorld(controller)
            -- Give the map one more tick to finish applying its graphics settings.
            if world and world == state.readyWorld then
                activeController, activeWorld = controller, world
            end
            if world and world == state.readyWorld and world ~= state.appliedWorld then
                applySettings(controller)
                state.appliedWorld = world
            end
            state.readyWorld = world
        end
    end
    return activeController, activeWorld
end

local function reportMap(controller, world)
    local mapName
    if controller then
        if not valid(hasAuthority) then hasAuthority = StaticFindObject("/Script/Engine.Actor:HasAuthority") end
        if not valid(hasAuthority) then error("HasAuthority unavailable") end
        if hasAuthority(controller) then
            mapName = world:match("/([%w_%- ]+)%.[^/]+$")
        end
    end

    local state = mapName and "playing" or "idle"
    mapName = mapName or markedMap
    if not mapName then return end
    local now = os.time()
    if mapName == markedMap and state == markedState and (state == "idle" or now < nextReport) then return end

    if not markerPath then
        local kismet = StaticFindObject("/Script/Engine.Default__KismetSystemLibrary")
        local getSavedDir = StaticFindObject("/Script/Engine.KismetSystemLibrary:GetProjectSavedDirectory")
        if not (valid(kismet) and valid(getSavedDir)) then error("GetProjectSavedDirectory unavailable") end
        local directory = getSavedDir(kismet):ToString()
        if directory == "" then error("Game save directory unavailable") end
        markerPath = directory:gsub("[/\\]+$", "") .. "/ARKSaveManager.map"
    end

    local file, err = io.open(markerPath, "w")
    if not file then error(err) end
    local written, writeError = file:write(mapName, "\n", state, "\n")
    local closed, closeError = file:close()
    if not written or not closed then error(writeError or closeError) end
    if state == "playing" and (mapName ~= markedMap or state ~= markedState) then
        log("local map: " .. mapName)
    end
    markedMap, markedState, nextReport = mapName, state, now + 5
end

NotifyOnNewObject("/Script/Engine.PlayerController", function(controller)
    if valid(controller) then
        controllers[controller:GetAddress()] = { controller = controller }
    end
end)

LoopInGameThreadWithDelay(1000, function()
    local ok, controller, world = pcall(checkControllers)
    if ok then
        lastError = nil
        local reported, err = pcall(reportMap, controller, world)
        if not reported and err ~= markerError then log("map report: " .. tostring(err)) end
        markerError = err
    elseif controller ~= lastError then
        log(tostring(controller))
        lastError = controller
    end
    return false
end)
log("loaded")
