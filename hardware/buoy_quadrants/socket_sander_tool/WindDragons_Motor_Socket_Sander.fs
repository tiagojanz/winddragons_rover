FeatureScript 3112;
import(path : "onshape/std/common.fs", version : "3112.0");

/*
 * WindDragons Rover - Motor Socket Sanding Tool Kit
 * Calibrated to 04_Quadrante_Motor in WindDragons_Buoy_Quadrants_V2.fs:
 *   - Socket bore (botSeat): dia 60.00 mm x 20.50 mm deep
 *   - Standpipe bore (pipeBore): dia 23.60 mm
 *   - Mating sleeve base (07_Camisa_Berco_Motor): dia 58.00 x 20.00 mm
 */

export const SOCKET_DIA_BOUNDS    = { (millimeter) : [40.0, 60.0, 100.0] } as LengthBoundSpec;
export const TARGET_DEPTH_BOUNDS  = { (millimeter) : [10.0, 20.5, 40.0] } as LengthBoundSpec;
export const BORE_DIA_BOUNDS      = { (millimeter) : [12.0, 23.6, 40.0] } as LengthBoundSpec;
export const SANDPAPER_T_BOUNDS   = { (millimeter) : [0.2, 0.8, 3.0] } as LengthBoundSpec;
export const STOP_RING_T_BOUNDS   = { (millimeter) : [0.5, 2.0, 5.0] } as LengthBoundSpec;

export enum SanderBoltSize
{
    annotation { "Name" : "M8 Hex Bolt (13 mm head)" }
    M8,
    annotation { "Name" : "M6 Hex Bolt (10 mm head)" }
    M6
}

annotation { "Feature Type Name" : "WindDragons Motor Socket Sander" }
export const windDragonsMotorSocketSander = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Target Socket Diameter" }
        isLength(definition.socketDia, SOCKET_DIA_BOUNDS);

        annotation { "Name" : "Target Socket Depth" }
        isLength(definition.targetDepth, TARGET_DEPTH_BOUNDS);

        annotation { "Name" : "Standpipe Through-Bore Diameter" }
        isLength(definition.boreDia, BORE_DIA_BOUNDS);

        annotation { "Name" : "Sandpaper Plus Glue Thickness" }
        isLength(definition.sandpaperThick, SANDPAPER_T_BOUNDS);

        annotation { "Name" : "Depth-Stop Spacer Ring Thickness" }
        isLength(definition.stopRingThick, STOP_RING_T_BOUNDS);

        annotation { "Name" : "Drill Arbor Bolt Size", "Default" : SanderBoltSize.M8 }
        definition.boltSize is SanderBoltSize;

        annotation { "Name" : "Include Depth-Stop Spacer Rings", "Default" : true }
        definition.includeStopRings is boolean;

        annotation { "Name" : "Include Sandpaper Cutting Stencil", "Default" : true }
        definition.includeStencil is boolean;
    }
    {
        const zAxis = line(vector(0, 0, 0) * millimeter, vector(0, 0, 1));
        const xzPlane = plane(vector(0, 0, 0) * millimeter, vector(0, -1, 0), vector(1, 0, 0));

        const flangeH = 6.0 * millimeter;
        const flangeR = definition.socketDia / 2 + 9.0 * millimeter;
        const puckBodyR = definition.socketDia / 2 - 0.5 * millimeter;
        const puckFaceR = definition.socketDia / 2 - 0.8 * millimeter;
        const pilotR = definition.boreDia / 2 - 0.3 * millimeter;
        const pilotH = 18.0 * millimeter;

        // Calibration: puckReach + stopRingThick - sandpaperThick = targetDepth
        const puckReach = definition.targetDepth + definition.stopRingThick - definition.sandpaperThick;
        const zFace = flangeH + puckReach;
        const zPilotTop = zFace + pilotH;

        const isM8 = (definition.boltSize == SanderBoltSize.M8);
        const boreR = isM8 ? (4.20 * millimeter) : (3.20 * millimeter);
        const hexAF = isM8 ? (13.30 * millimeter) : (10.30 * millimeter);
        const hexDepth = 15.70 * millimeter;
        const zHexFloor = zPilotTop - hexDepth;

        // 1. Revolved puck body (0% supports on Z = 0)
        var skPuck = newSketchOnPlane(context, id + "skPuck", { "sketchPlane" : xzPlane });
        skPolyline(skPuck, "puckProfile", {
            "points" : [
                vector(boreR + 0.5 * millimeter, 0.0 * millimeter),
                vector(flangeR - 0.6 * millimeter, 0.0 * millimeter),
                vector(flangeR, 0.6 * millimeter),
                vector(flangeR, flangeH - 0.6 * millimeter),
                vector(flangeR - 0.6 * millimeter, flangeH),
                vector(puckBodyR, flangeH),
                vector(puckBodyR, zFace - 0.3 * millimeter),
                vector(puckFaceR, zFace),
                vector(pilotR, zFace),
                vector(pilotR, zPilotTop - 2.0 * millimeter),
                vector(pilotR - 2.0 * millimeter, zPilotTop),
                vector(boreR, zPilotTop),
                vector(boreR, 0.5 * millimeter),
                vector(boreR + 0.5 * millimeter, 0.0 * millimeter)
            ]
        });
        skSolve(skPuck);
        opRevolve(context, id + "revPuck", {
            "entities" : qSketchRegion(id + "skPuck"),
            "axis" : zAxis,
            "angleForward" : 360 * degree
        });
        opDeleteBodies(context, id + "delSkPuck", {
            "entities" : qCreatedBy(id + "skPuck", EntityType.BODY)
        });

        // Captive hex pocket at pilot tip
        const xyHexPlane = plane(vector(0, 0, 0) * millimeter + zHexFloor * vector(0, 0, 1), vector(0, 0, 1), vector(1, 0, 0));
        var skHex = newSketchOnPlane(context, id + "skHex", { "sketchPlane" : xyHexPlane });
        const rCorner = hexAF / sqrt(3.0);
        var hexPts = [];
        for (var m = 0; m <= 6; m += 1)
        {
            const ang = (m % 6) * 60.0 * degree;
            hexPts = append(hexPts, vector(rCorner * cos(ang), rCorner * sin(ang)));
        }
        skPolyline(skHex, "hex", { "points" : hexPts });
        skSolve(skHex);
        opExtrude(context, id + "extHex", {
            "entities" : qSketchRegion(id + "skHex"),
            "direction" : vector(0, 0, 1),
            "endBound" : BoundingType.BLIND,
            "endDepth" : hexDepth + 2.0 * millimeter
        });
        opDeleteBodies(context, id + "delSkHex", {
            "entities" : qCreatedBy(id + "skHex", EntityType.BODY)
        });

        opBoolean(context, id + "cutHex", {
            "operationType" : BooleanOperationType.SUBTRACTION,
            "targets" : qCreatedBy(id + "revPuck", EntityType.BODY),
            "tools" : qCreatedBy(id + "extHex", EntityType.BODY)
        });
        var puckBody = qCreatedBy(id + "revPuck", EntityType.BODY);
        setProperty(context, {
            "entities" : puckBody,
            "propertyType" : PropertyType.NAME,
            "value" : isM8 ? "01_Bolacha_Lixa_M8" : "01B_Bolacha_Lixa_M6"
        });
        setProperty(context, {
            "entities" : puckBody,
            "propertyType" : PropertyType.APPEARANCE,
            "value" : color(0.18, 0.52, 0.85)
        });

        // 2. Stationary Anti-Scuff Depth-Stop Spacer Rings
        if (definition.includeStopRings)
        {
            const ringThicknesses = [
                definition.stopRingThick,
                definition.stopRingThick + 0.5 * millimeter,
                max(0.8 * millimeter, definition.stopRingThick - 0.5 * millimeter)
            ];
            const ringOffsets = [
                vector(92.0 * millimeter, 0 * millimeter, 0 * millimeter),
                vector(92.0 * millimeter, 92.0 * millimeter, 0 * millimeter),
                vector(92.0 * millimeter, -92.0 * millimeter, 0 * millimeter)
            ];
            const ringNames = [
                "02_Anel_Batente_Nominal",
                "03_Anel_Batente_Mais_0p5mm",
                "04_Anel_Batente_Menos_0p5mm"
            ];
            const rStopOut = flangeR + 3.0 * millimeter;
            const rStopIn  = definition.socketDia / 2 + 0.2 * millimeter;
            const cRing    = 0.4 * millimeter;

            for (var k = 0; k < 3; k += 1)
            {
                const hRing = ringThicknesses[k];
                var skRing = newSketchOnPlane(context, id + ("skRing" ~ k), { "sketchPlane" : xzPlane });
                skPolyline(skRing, "ring", {
                    "points" : [
                        vector(rStopOut - cRing, 0.0 * millimeter),
                        vector(rStopOut, cRing),
                        vector(rStopOut, hRing - cRing),
                        vector(rStopOut - cRing, hRing),
                        vector(rStopIn + cRing, hRing),
                        vector(rStopIn, hRing - cRing),
                        vector(rStopIn, cRing),
                        vector(rStopIn + cRing, 0.0 * millimeter),
                        vector(rStopOut - cRing, 0.0 * millimeter)
                    ]
                });
                skSolve(skRing);
                opRevolve(context, id + ("revRing" ~ k), {
                    "entities" : qSketchRegion(id + ("skRing" ~ k)),
                    "axis" : zAxis,
                    "angleForward" : 360 * degree
                });
                opDeleteBodies(context, id + ("delSkRing" ~ k), {
                    "entities" : qCreatedBy(id + ("skRing" ~ k), EntityType.BODY)
                });
                var ringBody = qCreatedBy(id + ("revRing" ~ k), EntityType.BODY);
                opTransform(context, id + ("mvRing" ~ k), {
                    "bodies" : ringBody,
                    "transform" : transform(ringOffsets[k])
                });
                setProperty(context, {
                    "entities" : ringBody,
                    "propertyType" : PropertyType.NAME,
                    "value" : ringNames[k]
                });
                setProperty(context, {
                    "entities" : ringBody,
                    "propertyType" : PropertyType.APPEARANCE,
                    "value" : color(0.92, 0.55, 0.14)
                });
            }
        }

        // 3. Sandpaper Cutting Stencil
        if (definition.includeStencil)
        {
            const rStOut = puckFaceR;
            const rStIn  = definition.boreDia / 2 + 0.1 * millimeter;
            const hSt    = 1.6 * millimeter;
            const cSt    = 0.2 * millimeter;

            var skSt = newSketchOnPlane(context, id + "skStencil", { "sketchPlane" : xzPlane });
            skPolyline(skSt, "stencil", {
                "points" : [
                    vector(rStOut - cSt, 0.0 * millimeter),
                    vector(rStOut, cSt),
                    vector(rStOut, hSt - cSt),
                    vector(rStOut - cSt, hSt),
                    vector(rStIn + cSt, hSt),
                    vector(rStIn, hSt - cSt),
                    vector(rStIn, cSt),
                    vector(rStIn + cSt, 0.0 * millimeter),
                    vector(rStOut - cSt, 0.0 * millimeter)
                ]
            });
            skSolve(skSt);
            opRevolve(context, id + "revStencil", {
                "entities" : qSketchRegion(id + "skStencil"),
                "axis" : zAxis,
                "angleForward" : 360 * degree
            });
            opDeleteBodies(context, id + "delSkStencil", {
                "entities" : qCreatedBy(id + "skStencil", EntityType.BODY)
            });
            var stBody = qCreatedBy(id + "revStencil", EntityType.BODY);
            opTransform(context, id + "mvStencil", {
                "bodies" : stBody,
                "transform" : transform(vector(-85.0 * millimeter, 0 * millimeter, 0 * millimeter))
            });
            setProperty(context, {
                "entities" : stBody,
                "propertyType" : PropertyType.NAME,
                "value" : "05_Molde_Corte_Lixa"
            });
            setProperty(context, {
                "entities" : stBody,
                "propertyType" : PropertyType.APPEARANCE,
                "value" : color(0.16, 0.72, 0.48)
            });
        }
    });
