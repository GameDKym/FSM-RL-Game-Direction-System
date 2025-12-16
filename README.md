# FSMRL: Progressive Learning with FSM and Reinforcement Learning

## 🎯 Project Overview

This project explores **progressive learning** by combining Finite State Machine (FSM) with Unity ML-Agents for dynamic game direction. The AI system learns to control game atmosphere (overlay effects, BGM pitch, camera shake) through three progressive phases.

### Research Question
*Can an AI agent learn effective game direction by progressively transitioning from observing a rule-based FSM to making independent decisions?*

## 🏆 Key Achievements

- ✅ Designed and implemented **3-phase progressive learning system**
- ✅ Collected **33 game sessions** with detailed metrics (18,000+ steps per session)
- ✅ Successfully trained **3 ML-Agents models** (.onnx files)
- ✅ Created automated **Python data analysis pipeline**
- ✅ Achieved game completion in Phase 3 (300s survival with Agent-only control)

## 📊 Experiment Structure

```
Phase 1: Observe Teacher
├─ FSM controls all game direction
├─ Agent observes and learns FSM's decisions
└─ 14 game sessions collected

Phase 2: Learn from Teacher  
├─ FSM + Agent work together
├─ Agent starts making decisions with FSM guidance
└─ 11 game sessions collected

Phase 3: Independent Agent
├─ Agent makes all decisions independently
├─ FSM disabled, full autonomous control
└─ 8 game sessions collected
```

## 📁 Project Structure

```
FSMRL/
├── Assets/
│   └── UndeadSurvivor/
│       ├── Codes/              # C# game scripts (29 files)
│       │   ├── GameDirectorFSM.cs      # FSM implementation
│       │   ├── GameAgent.cs            # ML-Agents implementation
│       │   ├── GameManager.cs          # Core game manager
│       │   └── (26 other scripts)
│       ├── Data/               # ScriptableObjects for items
│       ├── Prefabs/            # Game prefabs
│       ├── Sprites/            # 2D sprites
│       └── Audio/              # Sound effects and BGM
│
├── config/
│   ├── ppo_config.yaml         # ML-Agents training configuration
│   ├── AgentLogger.py          # Python data analysis script
│   ├── Phase1/                 # 14 CSV files (FSM-only)
│   ├── Phase2/                 # 11 CSV files (Hybrid)
│   ├── Phase3/                 # 8 CSV files (Agent-only)
│   └── results/
│       ├── phase1_observe_teacher/
│       │   └── Nova.onnx       # Trained model
│       ├── phase2_Learn_From_Teacher/
│       │   └── Nova.onnx       # Trained model
│       └── phase3_Independent_Agent/
│           └── Nova.onnx       # Trained model
│
└── README.md                   # This file
```

## 🛠️ Tech Stack

### Game Development
- **Engine**: Unity 2022.3.51f1 LTS
- **Language**: C# 10
- **Rendering**: Universal Render Pipeline (URP)
- **Input**: New Input System

### Machine Learning
- **Framework**: Unity ML-Agents Release 21
- **Algorithm**: PPO (Proximal Policy Optimization)
- **Model Format**: ONNX
- **Training Environment**: Python 3.10

### Data Analysis
- **Language**: Python 3.10
- **Libraries**: Pandas, NumPy, Matplotlib, Seaborn

## 🎮 Game Direction System

### FSM (Finite State Machine)
Three-state system for dynamic game atmosphere:
- **Normal**: Healthy player state (HP > 50%)
- **Danger**: Moderate threat (30% < HP ≤ 50%)
- **Critical**: High danger (HP ≤ 30%)

### ML-Agent Architecture

**Observation Space** (17 features):
- Health ratio (0-1)
- Enemy count
- Player movement vector
- Nearest enemy distance
- Regeneration status
- FSM state and metrics (for Phase 1 & 2)
- Previous action values

**Action Space** (3 continuous):
- Overlay alpha (0-1): Screen overlay intensity
- BGM pitch (0.5-1.5): Background music pitch
- Shake power (0-1): Camera shake intensity

**Reward System**:
- Performance improvement: +0.5 max
- Direction appropriateness: +0.3 max
- Stability: +0.2 max
- Teacher imitation (Phase 1 & 2): +0.4 scale

## 🚀 How to Run

### Prerequisites
```bash
Unity 2022.3 LTS or later
Python 3.10+
ML-Agents 1.1.0
```

### Installation

1. **Clone the repository**
```bash
git clone https://github.com/yourusername/FSMRL.git
cd FSMRL
```

2. **Install Python dependencies**
```bash
pip install mlagents==1.1.0 pandas matplotlib seaborn numpy
```

3. **Open in Unity**
- Open Unity Hub
- Add project from disk
- Select the FSMRL folder

### Training (Optional - Models already trained)

```bash
# Phase 1: Observe Teacher
mlagents-learn config/ppo_config.yaml --run-id=phase1_observe_teacher

# Phase 2: Learn from Teacher
mlagents-learn config/ppo_config.yaml --run-id=phase2_learn_from_teacher

# Phase 3: Independent Agent
mlagents-learn config/ppo_config.yaml --run-id=phase3_independent_agent
```

### Data Analysis

```bash
cd config
python AgentLogger.py
```

This will generate:
- `phase_summary_table.png` - Overall statistics table
- `phase_performance_comparison.png` - Performance metrics comparison
- `phase_direction_analysis.png` - Direction effectiveness analysis
- `progressive_learning_curve.png` - Learning progression visualization

## 📈 Key Features

### 1. Adaptive FSM Director
- Dynamic state transitions based on player health
- Hysteresis system to prevent state flickering
- Optimized 30Hz update rate (2x frame skipping)
- Health regeneration integration

### 2. Progressive Learning System
```
Phase 1 (Imitation Learning)
├─ Agent observes FSM's expert decisions
├─ Learns through behavioral cloning
└─ High teacher imitation weight (0.4)

Phase 2 (Hybrid Learning)
├─ Agent and FSM work collaboratively
├─ Gradual reduction of FSM guidance
└─ Balanced reward (performance + imitation)

Phase 3 (Independent Learning)
├─ Agent operates completely independently
├─ Pure performance-based rewards
└─ FSM disabled entirely
```

### 3. Comprehensive Logging System
- Real-time data collection (60 FPS)
- 22 metrics per step including:
  - Game state (health, enemies, time)
  - Player actions (movement, combat)
  - Direction outputs (overlay, BGM, shake)
  - Performance scores (efficiency, survival, engagement)
  - FSM states (for comparison)

## 📊 Preliminary Results

### Data Overview
| Phase | Sessions | Avg Steps | Completion Rate |
|-------|----------|-----------|-----------------|
| Phase 1 | 14 | ~7,000 | Low |
| Phase 2 | 11 | ~10,000 | Medium |
| Phase 3 | 8 | ~15,000 | High |

**Notable Achievement**: Phase 3 achieved full game completion (300s survival) with Agent-only control, demonstrating successful progressive learning.

### Analysis
Run `python config/AgentLogger.py` for detailed statistical analysis including:
- Survival time comparison
- Direction effectiveness metrics
- Performance score trends
- Progressive improvement visualization

## 🎓 Academic Context

This project was conducted as part of undergraduate research at:
- **Institution**: Gunsan University
- **Department**: Computer Software (4th Year)
- **Author**: KimYongMin
- **Research Focus**: Combining rule-based AI with deep reinforcement learning

### Research Contributions
1. **Novel Progressive Learning Framework**: Smooth transition from rule-based to learned behavior
2. **Quantitative Evaluation**: Objective metrics for game direction quality
3. **Practical Implementation**: Working system in commercial game genre (Vampire Survivors-like)
4. **Open Source**: Reproducible research with public code and data

## 🔬 Future Work

- [ ] Extend to more game genres
- [ ] Compare with pure RL baseline (no FSM)
- [ ] Real-time player feedback integration
- [ ] Multi-agent collaborative direction
- [ ] Transfer learning to different games

## 📚 Related Work

- Unity ML-Agents: https://github.com/Unity-Technologies/ml-agents
- PPO Algorithm: https://arxiv.org/abs/1707.06347
- Vampire Survivors: https://poncle.itch.io/vampire-survivors

## 📄 License

MIT License - Feel free to use for research and educational purposes.

## 👤 Contact

- **Author**: KimYongMin
- **University**: Gunsan University, Computer Software (4th Year)
- **Project**: Undergraduate Research Project
- **GitHub**: [Your GitHub Profile]
- **Email**: [Your Email]

## 🙏 Acknowledgments

- Unity ML-Agents Team for the excellent framework
- Gunsan University Computer Software Department
- Open-source game assets from Unity Asset Store

---

**Last Updated**: December 2024
**Unity Version**: 2022.3.51f1 LTS
**ML-Agents Version**: Release 21
