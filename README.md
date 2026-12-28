# Autonomous Car Parking with Reinforcement Learning

**A Unity-based autonomous parking simulation that uses reinforcement learning to train a vehicle to navigate toward a target parking space, align its orientation, and complete parking maneuvers.**

Built with **Unity 6**, **C#**, and **Unity ML-Agents**, this project explores autonomous vehicle control, environment perception, reward shaping, and reinforcement learning through physics-based simulations.

## Overview

The project investigates how reinforcement learning agents can learn autonomous parking behavior through interaction with a simulated environment.

Instead of relying on predefined parking trajectories, the learning-based controller receives observations about the vehicle, parking target, and surrounding obstacles, then generates continuous acceleration and steering commands.

The repository contains multiple experimental environments covering vehicle movement, camera-based learning experiments, parking control, and structured evaluation.

## Key Features

- **Reinforcement Learning:** Autonomous vehicle control using Unity ML-Agents.
- **Physics-Based Vehicle Dynamics:** Acceleration, reverse movement, steering, and braking using Unity's physics system.
- **Environment Perception:** Eight directional raycast-based distance sensors for obstacle detection.
- **Curriculum Learning:** Progressive training scenarios with different vehicle starting positions and orientations.
- **Reward Shaping:** Feedback based on distance, alignment, vehicle speed, and parking-space occupancy.
- **Parking Validation:** Evaluation of vehicle position, orientation, speed, and collider containment.
- **Simulation Testing:** Configurable experiments for initial position, orientation, and obstacle count.
- **Performance Logging:** CSV-based recording of experimental results and performance metrics.
- **Trained Models:** ONNX model files from reinforcement learning experiments.

## Technologies

| Technology | Purpose |
|---|---|
| Unity 6 | Simulation environment and physics |
| C# | Vehicle control, sensors, and simulation logic |
| Unity ML-Agents 4.0 | Reinforcement learning environment and agent integration |
| Unity Input System | Manual control and heuristic testing |
| ONNX | Storage and inference of trained neural network models |
| TextMesh Pro | Simulation information and debugging UI |
| CSV | Experimental results and performance analysis |

## Reinforcement Learning Architecture

The primary parking agent is implemented using Unity ML-Agents and interacts with the simulation through observations, continuous actions, and rewards.

### Observation Space

The trajectory-planning parking agent uses an **18-dimensional observation vector**.

| Observation | Dimensions |
|---|---:|
| Relative target position | 2 |
| Distance to parking target | 1 |
| Relative target orientation | 2 |
| Heading alignment and direction | 2 |
| Local vehicle velocity | 2 |
| Angular velocity (yaw rate) | 1 |
| Eight directional obstacle sensors | 8 |
| **Total** | **18** |

The eight raycast sensor directions are distributed around the vehicle at 45-degree intervals, providing proximity information about nearby obstacles.

### Action Space

The agent produces two continuous actions:

| Action | Range | Description |
|---|---|---|
| Acceleration / Braking | [-1, 1] | Controls forward and reverse movement |
| Steering | [-1, 1] | Controls steering direction |

The actions are passed to the physics-based vehicle controller.

### Reward Function

The reward design combines multiple objectives to encourage successful parking behavior:

- **Distance reward:** Encourages movement toward the parking target.
- **Containment reward:** Rewards increasing overlap with the parking region.
- **Alignment reward:** Encourages correct vehicle orientation.
- **Speed reward:** Encourages reducing speed near the destination.
- **Trajectory reward:** Encourages appropriate positioning along the parking axis.
- **Time penalty:** Discourages unnecessarily long episodes.
- **Collision penalties:** Penalizes collisions with obstacles and walls.
- **Completion reward:** Rewards successful parking and terminates the episode.

Successful parking is determined by evaluating the vehicle's containment within the target region, alignment, speed, and distance from the parking-space center.

## Curriculum Learning

The project includes three progressive parking scenarios, controlled through the `parking_lesson` environment parameter.

| Stage | Scenario | Description |
|---|---|---|
| Lesson 0 | Basic Reverse Parking | Vehicle starts close to the target in a predefined reverse-parking orientation |
| Lesson 1 | Variable Orientation | Introduces greater variation in vehicle position and heading |
| Lesson 2 | Randomized Parking | Randomizes the vehicle's starting position and orientation |

This approach allows different task difficulties to be explored during reinforcement learning.

## Simulation and Evaluation

The project includes a configurable testing environment for evaluating parking behavior under different initial conditions.

Three experimental phases are supported:

**1. Distance Testing**

Evaluates parking behavior from different starting distances and lateral offsets.

**2. Orientation Testing**

Evaluates the controller under different initial vehicle orientations.

**3. Obstacle Testing**

Introduces varying numbers of obstacles to examine parking behavior in more constrained environments.

The testing system supports repeated trials and records the results in CSV format.

### Recorded Metrics

- Test phase and initial configuration
- Number of obstacles
- Trial number
- Outcome (Success, Crash, or Timeout)
- Completion time
- Average speed
- Final distance error
- Final angular error
- Calculated performance score

Sample simulation output files are included in the repository as `SimulationResults_*.csv`.

The scoring implementation evaluates successful trials using completion time, while unsuccessful trials use measures of progress, obstacle configuration, and orientation.

## Project Structure

```text
CarParkingSystem/
├── Assets/
│   ├── CarPark_CarMovement/
│   │   ├── Scenes/
│   │   └── Scripts/
│   │       └── CarControl/
│   │
│   ├── CarParkingSystem_TEST/
│   │   ├── Scenes/
│   │   └── Scripts/
│   │       ├── AgentCar/
│   │       ├── Input/
│   │       ├── Roller/
│   │       └── TestTrain/
│   │
│   ├── CameraLearning_TEST/
│   │   ├── Scenes/
│   │   └── Scripts/
│   │       └── CameraLearning/
│   │
│   ├── TrajectoryPlanning_TestDemo/
│   │   ├── Scenes/
│   │   └── Scripts/
│   │       ├── CarControl/
│   │       ├── SensingUnit/
│   │       ├── VisualDebugger/
│   │       └── codes/
│   │
│   ├── ML-Agents/
│   ├── Scenes/
│   └── ToonCarPack/
│
├── Packages/
├── ProjectSettings/
└── SimulationResults_*.csv
```

## Getting Started

### Prerequisites

- Unity Hub
- Unity Editor **6000.2.9f1**
- Unity ML-Agents package (included in the project dependencies)
- Python and the ML-Agents training tools, if retraining agents

### Installation

**1. Clone the repository**

```bash
git clone https://github.com/emirhan-yasar/CarParkingSystem.git
```

**2. Open the project in Unity**

Add the cloned project through Unity Hub and open it using the specified Unity Editor version.

**3. Open an experimental scene**

For example:

```text
Assets/TrajectoryPlanning_TestDemo/Scenes/TrajectoryPlanningScene_0.unity
```

Other scenes are available for vehicle control, parking experiments, and camera-related learning tests.

**4. Configure the ML-Agents behavior**

Select the relevant agent in the Unity scene and configure its Behavior Parameters component.

Depending on the experiment, use an assigned ONNX model for inference, a heuristic control mode for manual testing, or the training setup.

**5. Run the simulation**

Enter Play Mode in the Unity Editor to run the configured environment.

Some experimental scenes require scene-specific references and configuration.

## Experimental Models

The repository includes multiple ONNX model files representing different iterations of reinforcement learning experiments.

These models can be assigned to compatible ML-Agents behavior components for inference.

Model compatibility depends on the agent's observation and action configuration.

## Research Focus

This project provides an experimental environment for investigating:

- Reinforcement learning for autonomous vehicle control
- Vehicle positioning and orientation estimation
- Reward-function design
- Curriculum-based learning
- Sensor-based obstacle perception
- Physics-based navigation
- Autonomous parking performance evaluation

The repository represents an experimental implementation rather than a production-ready autonomous driving system.

## Results and Physical Vehicle Deployment

The reinforcement learning training was completed successfully. The trained neural network was subsequently deployed and executed on a physical vehicle, extending the project beyond simulation into real-world vehicle control.

This simulation-to-real (Sim2Real) deployment demonstrates the practical applicability of the learned parking policy on physical hardware.

## Author

**Mustafa Emirhan Yaşar**

[GitHub](https://github.com/emirhan-yasar) | [LinkedIn](https://www.linkedin.com/in/emirhan-yasar)
