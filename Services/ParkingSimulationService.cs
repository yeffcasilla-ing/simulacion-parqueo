using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Parqueo.Services
{
    public enum TrafficLightState
    {
        Green,
        Yellow,
        Red
    }

    public enum VehiclePhase
    {
        ApproachingGate,
        DrivingToSpotX,
        ParkingIntoSpot,
        Parked,
        LeavingSpotToLane,
        ExitingLane,
        Exited
    }

    public class ParkingSpot
    {
        public int Id { get; init; }
        public string Code => $"P{Id}";
        public Rectangle Bounds { get; init; }
        public bool IsTopRow { get; init; }
        public Vehicle? AssignedVehicle { get; set; }
        public bool IsOccupied => AssignedVehicle != null;
    }

    public class Vehicle
    {
        public int Id { get; init; }
        public string Plate { get; init; } = string.Empty;
        public string SpriteKey { get; init; } = "car_blue.png";
        public float X { get; set; }
        public float Y { get; set; }
        public float AngleDegrees { get; set; }
        public VehiclePhase Phase { get; set; }
        public ParkingSpot TargetSpot { get; init; } = null!;
        public int ParkedTicks { get; set; }
    }

    public class ParkingSimulationService
    {
        private static readonly string[] SpriteKeys =
        {
            "car_blue.png", "car_red.png", "car_emerald.png", "car_amber.png", "car_purple.png"
        };

        private readonly Random _rng = new();
        private readonly List<ParkingSpot> _spots = new();
        private readonly List<Vehicle> _vehicles = new();
        private int _nextVehicleId = 1;
        private int _autoTickCounter;

        public const float LaneCenterY = 278f;
        public const float GateX = 148f;
        public const float ExitX = 760f;

        public IReadOnlyList<ParkingSpot> Spots => _spots;
        public IReadOnlyList<Vehicle> Vehicles => _vehicles;

        public int TotalCapacity => _spots.Count;
        public int OccupiedCount => _spots.Count(s => s.IsOccupied);
        public int AvailableCount => TotalCapacity - OccupiedCount;
        public int TotalEntries { get; private set; }
        public int TotalExits { get; private set; }
        public bool AutoMode { get; set; } = true;
        public float BarrierAngle { get; private set; } // 0 = cerrada (vertical), 90 = abierta
        public TrafficLightState TrafficLight { get; private set; } = TrafficLightState.Green;
        public string LastEventMessage { get; private set; } = "Sistema de parqueo listo. Cupos disponibles.";

        public ParkingSimulationService()
        {
            InitializeSpots();
        }

        private void InitializeSpots()
        {
            _spots.Clear();
            int startX = 225;
            int spacingX = 122;
            int spotW = 94;
            int spotH = 126;

            for (int i = 0; i < 4; i++)
            {
                _spots.Add(new ParkingSpot
                {
                    Id = i + 1,
                    Bounds = new Rectangle(startX + i * spacingX, 62, spotW, spotH),
                    IsTopRow = true
                });
            }

            for (int i = 0; i < 4; i++)
            {
                _spots.Add(new ParkingSpot
                {
                    Id = i + 5,
                    Bounds = new Rectangle(startX + i * spacingX, 378, spotW, spotH),
                    IsTopRow = false
                });
            }
        }

        public bool TryEnterVehicle()
        {
            var freeSpot = _spots.FirstOrDefault(s => !s.IsOccupied);
            if (freeSpot == null)
            {
                TrafficLight = TrafficLightState.Red;
                LastEventMessage = "Parqueo lleno: acceso detenido por semáforo en ROJO.";
                return false;
            }

            if (_vehicles.Any(v => v.Phase == VehiclePhase.ApproachingGate && v.X < GateX + 60))
            {
                LastEventMessage = "Espere a que el vehículo en la entrada cruce la barrera.";
                return false;
            }

            int id = _nextVehicleId++;
            string plate = $"A{100000 + _rng.Next(899999)}";
            var vehicle = new Vehicle
            {
                Id = id,
                Plate = plate,
                SpriteKey = SpriteKeys[(id - 1) % SpriteKeys.Length],
                X = 24f,
                Y = LaneCenterY,
                AngleDegrees = 0f,
                Phase = VehiclePhase.ApproachingGate,
                TargetSpot = freeSpot
            };

            freeSpot.AssignedVehicle = vehicle;
            _vehicles.Add(vehicle);
            TotalEntries++;
            LastEventMessage = $"Vehículo {plate} ingresando hacia la plaza {freeSpot.Code}.";
            UpdateTrafficLight();
            return true;
        }

        public bool TryExitOldestVehicle()
        {
            var parked = _vehicles
                .Where(v => v.Phase == VehiclePhase.Parked)
                .OrderByDescending(v => v.ParkedTicks)
                .FirstOrDefault();

            if (parked == null)
            {
                LastEventMessage = "No hay vehículos estacionados listos para salir.";
                return false;
            }

            parked.Phase = VehiclePhase.LeavingSpotToLane;
            LastEventMessage = $"Vehículo {parked.Plate} saliendo de la plaza {parked.TargetSpot.Code}.";
            return true;
        }

        public void Reset()
        {
            _vehicles.Clear();
            foreach (var spot in _spots)
            {
                spot.AssignedVehicle = null;
            }
            TotalEntries = 0;
            TotalExits = 0;
            BarrierAngle = 0f;
            _autoTickCounter = 0;
            TrafficLight = TrafficLightState.Green;
            LastEventMessage = "Simulación reiniciada. Todas las plazas están disponibles.";
        }

        public void Step()
        {
            const float speed = 4.2f;
            bool gateRequested = false;

            foreach (var v in _vehicles)
            {
                float spotCenterX = v.TargetSpot.Bounds.X + v.TargetSpot.Bounds.Width / 2f;
                float spotCenterY = v.TargetSpot.Bounds.Y + v.TargetSpot.Bounds.Height / 2f;

                switch (v.Phase)
                {
                    case VehiclePhase.ApproachingGate:
                        gateRequested = true;
                        if (v.X < GateX - 28f)
                        {
                            v.X += speed;
                        }
                        else if (BarrierAngle >= 75f)
                        {
                            v.X += speed;
                            if (v.X >= GateX + 32f)
                            {
                                v.Phase = VehiclePhase.DrivingToSpotX;
                            }
                        }
                        break;

                    case VehiclePhase.DrivingToSpotX:
                        if (v.X < GateX + 68f) gateRequested = true;
                        v.AngleDegrees = 0f;
                        if (Math.Abs(v.X - spotCenterX) <= speed)
                        {
                            v.X = spotCenterX;
                            v.Phase = VehiclePhase.ParkingIntoSpot;
                            v.AngleDegrees = v.TargetSpot.IsTopRow ? -90f : 90f;
                        }
                        else
                        {
                            v.X += Math.Sign(spotCenterX - v.X) * speed;
                        }
                        break;

                    case VehiclePhase.ParkingIntoSpot:
                        v.AngleDegrees = v.TargetSpot.IsTopRow ? -90f : 90f;
                        if (Math.Abs(v.Y - spotCenterY) <= speed)
                        {
                            v.Y = spotCenterY;
                            v.Phase = VehiclePhase.Parked;
                            LastEventMessage = $"Vehículo {v.Plate} estacionado en {v.TargetSpot.Code}.";
                        }
                        else
                        {
                            v.Y += Math.Sign(spotCenterY - v.Y) * speed;
                        }
                        break;

                    case VehiclePhase.Parked:
                        v.ParkedTicks++;
                        break;

                    case VehiclePhase.LeavingSpotToLane:
                        v.AngleDegrees = v.TargetSpot.IsTopRow ? 90f : -90f;
                        if (Math.Abs(v.Y - LaneCenterY) <= speed)
                        {
                            v.Y = LaneCenterY;
                            v.AngleDegrees = 0f;
                            v.TargetSpot.AssignedVehicle = null;
                            v.Phase = VehiclePhase.ExitingLane;
                            UpdateTrafficLight();
                        }
                        else
                        {
                            v.Y += Math.Sign(LaneCenterY - v.Y) * speed;
                        }
                        break;

                    case VehiclePhase.ExitingLane:
                        v.AngleDegrees = 0f;
                        v.X += speed * 1.15f;
                        if (v.X > ExitX)
                        {
                            v.Phase = VehiclePhase.Exited;
                            TotalExits++;
                            LastEventMessage = $"Vehículo {v.Plate} salió del estacionamiento. Cupos libres: {AvailableCount}.";
                        }
                        break;
                }
            }

            _vehicles.RemoveAll(v => v.Phase == VehiclePhase.Exited);

            // Animación fluida de la barrera
            if (gateRequested)
                BarrierAngle = Math.Min(90f, BarrierAngle + 7f);
            else
                BarrierAngle = Math.Max(0f, BarrierAngle - 6f);

            UpdateTrafficLight(gateRequested);

            // Lógica de simulación automática
            if (AutoMode)
            {
                _autoTickCounter++;
                if (_autoTickCounter % 75 == 0)
                {
                    if (AvailableCount > 0 && (_rng.NextDouble() < 0.7 || OccupiedCount < 3))
                    {
                        TryEnterVehicle();
                    }
                    else if (OccupiedCount > 0)
                    {
                        TryExitOldestVehicle();
                    }
                }
                else if (_autoTickCounter % 140 == 0 && OccupiedCount >= 5)
                {
                    TryExitOldestVehicle();
                }
            }
        }

        private void UpdateTrafficLight(bool vehicleCrossingGate = false)
        {
            if (AvailableCount == 0)
            {
                TrafficLight = TrafficLightState.Red;
            }
            else if (vehicleCrossingGate || BarrierAngle > 15f)
            {
                TrafficLight = TrafficLightState.Yellow;
            }
            else
            {
                TrafficLight = TrafficLightState.Green;
            }
        }
    }
}
