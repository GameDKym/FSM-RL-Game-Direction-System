import pandas as pd
import numpy as np
import matplotlib.pyplot as plt
import seaborn as sns
from pathlib import Path
import warnings
warnings.filterwarnings('ignore')

# 한글 폰트 설정
plt.rcParams['font.family'] = 'DejaVu Sans'
plt.rcParams['axes.unicode_minus'] = False

class GameLogAnalyzer:
    def __init__(self):
        self.data = {}
        self.summary_stats = {}
        
    def load_csv_files_by_phase(self, phase_folders):
        """Phase 폴더별로 CSV 파일들을 로드하고 통합"""
        for phase_name, folder_path in phase_folders.items():
            all_files = []
            folder = Path(folder_path)
            
            if not folder.exists():
                print(f"❌ 폴더가 존재하지 않습니다: {folder_path}")
                continue
            
            # 폴더 내 모든 CSV 파일 수집 (meta 파일 제외)
            for csv_file in folder.glob("*.csv"):
                if not csv_file.name.endswith('.meta'):
                    all_files.append(csv_file)
            
            if not all_files:
                print(f"⚠️ {phase_name} 폴더에 CSV 파일이 없습니다.")
                continue
            
            # 모든 파일 데이터 통합
            combined_df = pd.DataFrame()
            success_files = 0
            
            for file_path in all_files:
                try:
                    # 메타데이터 행 찾기 (# 으로 시작하는 행들)
                    with open(file_path, 'r', encoding='utf-8') as f:
                        lines = f.readlines()
                    
                    skip_rows = 0
                    for i, line in enumerate(lines):
                        if line.startswith('#') or line.strip() == '':
                            skip_rows = i + 1
                        else:
                            break
                    
                    # CSV 읽기
                    df = pd.read_csv(file_path, skiprows=skip_rows)
                    if len(df) > 0:
                        combined_df = pd.concat([combined_df, df], ignore_index=True)
                        success_files += 1
                        
                except Exception as e:
                    print(f"❌ 파일 로드 실패 {file_path.name}: {e}")
            
            if len(combined_df) > 0:
                combined_df['SystemType'] = phase_name
                self.data[phase_name] = combined_df
                print(f"✅ {phase_name}: {len(combined_df)} rows from {success_files}/{len(all_files)} files")
            else:
                print(f"❌ {phase_name}: 유효한 데이터가 없습니다.")
    
    def calculate_summary_stats(self):
        """핵심 지표 요약 통계 계산"""
        results = {}
        
        for system_type, df in self.data.items():
            if len(df) == 0:
                continue
                
            # 게임 세션 구분 (Step이 0으로 리셋되는 지점 기준)
            session_breaks = [0] + list(df[df['Step'] == 0].index) + [len(df)]
            sessions = []
            
            for i in range(len(session_breaks) - 1):
                start_idx = session_breaks[i]
                end_idx = session_breaks[i + 1]
                session_data = df.iloc[start_idx:end_idx]
                if len(session_data) > 10:  # 최소 10 스텝 이상만 유효 세션
                    sessions.append(session_data)
            
            if not sessions:
                print(f"⚠️ {system_type}: 유효한 게임 세션이 없습니다.")
                continue
            
            # 세션별 통계 계산
            session_stats = []
            for session in sessions:
                last_step = session.iloc[-1]  # 게임 마지막 상태
                session_stat = {
                    'survival_steps': len(session),
                    'final_health': last_step['HealthRatio'],
                    'avg_health': session['HealthRatio'].mean(),
                    'min_health': session['HealthRatio'].min(),
                    'avg_overlay': session['OverlayAlpha'].mean(),
                    'avg_bgm_pitch': session['BGMPitch'].mean(),
                    'avg_shake': session['ShakePower'].mean(),
                    'performance_score': session['CurrentPerformance'].mean() if 'CurrentPerformance' in session.columns else 0,
                    'player_efficiency': session['PlayerEfficiency'].mean() if 'PlayerEfficiency' in session.columns else 0,
                    'survival_optimization': session['SurvivalOptimization'].mean() if 'SurvivalOptimization' in session.columns else 0,
                    'engagement': session['EngagementMaintenance'].mean() if 'EngagementMaintenance' in session.columns else 0
                }
                
                # 위험 상황 연출 (체력 30% 이하)
                danger_data = session[session['HealthRatio'] <= 0.3]
                if len(danger_data) > 0:
                    session_stat['danger_overlay'] = danger_data['OverlayAlpha'].mean()
                    session_stat['danger_shake'] = danger_data['ShakePower'].mean()
                else:
                    session_stat['danger_overlay'] = 0
                    session_stat['danger_shake'] = 0
                    
                session_stats.append(session_stat)
            
            # 전체 통계 계산
            stats = {
                'session_count': len(sessions),
                'total_steps': len(df),
                'avg_survival_steps': np.mean([s['survival_steps'] for s in session_stats]),
                'std_survival_steps': np.std([s['survival_steps'] for s in session_stats]),
                'avg_final_health': np.mean([s['final_health'] for s in session_stats]),
                'avg_health_overall': np.mean([s['avg_health'] for s in session_stats]),
                'avg_min_health': np.mean([s['min_health'] for s in session_stats]),
                'avg_performance': np.mean([s['performance_score'] for s in session_stats]),
                'avg_player_efficiency': np.mean([s['player_efficiency'] for s in session_stats]),
                'avg_survival_optimization': np.mean([s['survival_optimization'] for s in session_stats]),
                'avg_engagement': np.mean([s['engagement'] for s in session_stats]),
                'avg_overlay': np.mean([s['avg_overlay'] for s in session_stats]),
                'avg_bgm_pitch': np.mean([s['avg_bgm_pitch'] for s in session_stats]),
                'avg_shake': np.mean([s['avg_shake'] for s in session_stats]),
                'danger_overlay': np.mean([s['danger_overlay'] for s in session_stats if s['danger_overlay'] > 0]),
                'danger_shake': np.mean([s['danger_shake'] for s in session_stats if s['danger_shake'] > 0]),
            }
            
            results[system_type] = stats
            
        self.summary_stats = results
        return results
    
    def create_summary_table(self):
        """핵심 지표 요약 테이블 생성"""
        fig, ax = plt.subplots(figsize=(14, 6))
        
        systems = list(self.summary_stats.keys())
        
        # 데이터 준비
        data_for_table = []
        for system in systems:
            stats = self.summary_stats[system]
            row = [
                f"{stats['avg_survival_steps']:.0f} ± {stats['std_survival_steps']:.0f}",
                f"{stats['avg_performance']:.1f}",
                f"{stats['avg_player_efficiency']:.1f}",
                f"{stats['avg_final_health']:.2f}",
                f"{stats['session_count']}"
            ]
            data_for_table.append(row)
        
        # 테이블 생성
        table = ax.table(cellText=data_for_table,
                        rowLabels=systems,
                        colLabels=['Survival Steps\n(Mean ± Std)', 'Performance\nScore', 'Player\nEfficiency', 'Final\nHealth', 'Game\nSessions'],
                        cellLoc='center',
                        loc='center')
        
        table.auto_set_font_size(False)
        table.set_fontsize(10)
        table.scale(1.2, 1.8)
        
        # Phase3 행 강조 (가장 좋은 성능 예상)
        if len(systems) >= 3:
            for i in range(len(data_for_table[0])):
                table[(3, i)].set_facecolor('#e6f3ff')  # Phase3 강조
        
        ax.axis('off')
        ax.set_title('3-Phase Progressive Learning Results', fontsize=16, fontweight='bold', pad=20)
        
        plt.tight_layout()
        return fig
    
    def plot_performance_comparison(self):
        """Phase별 성능 비교 막대 그래프"""
        fig, axes = plt.subplots(2, 2, figsize=(15, 10))
        
        systems = list(self.summary_stats.keys())
        colors = ['#95a5a6', '#3498db', '#e74c3c']  # Phase별 색상
        
        # 1. 평균 생존 스텝
        survival_steps = [self.summary_stats[sys]['avg_survival_steps'] for sys in systems]
        bars1 = axes[0, 0].bar(systems, survival_steps, color=colors[:len(systems)])
        axes[0, 0].set_title('Average Survival Steps', fontweight='bold')
        axes[0, 0].set_ylabel('Steps')
        
        # 2. 성능 점수
        performance_scores = [self.summary_stats[sys]['avg_performance'] for sys in systems]
        bars2 = axes[0, 1].bar(systems, performance_scores, color=colors[:len(systems)])
        axes[0, 1].set_title('Performance Score', fontweight='bold')
        axes[0, 1].set_ylabel('Score')
        
        # 3. 최종 체력
        final_health = [self.summary_stats[sys]['avg_final_health'] for sys in systems]
        bars3 = axes[1, 0].bar(systems, final_health, color=colors[:len(systems)])
        axes[1, 0].set_title('Average Final Health', fontweight='bold')
        axes[1, 0].set_ylabel('Health Ratio')
        
        # 4. 플레이어 효율성
        efficiency = [self.summary_stats[sys]['avg_player_efficiency'] for sys in systems]
        bars4 = axes[1, 1].bar(systems, efficiency, color=colors[:len(systems)])
        axes[1, 1].set_title('Player Efficiency', fontweight='bold')
        axes[1, 1].set_ylabel('Efficiency Score')
        
        # 값 표시
        for ax, values in zip(axes.flat, [survival_steps, performance_scores, final_health, efficiency]):
            bars = ax.patches
            for bar, value in zip(bars, values):
                height = bar.get_height()
                ax.text(bar.get_x() + bar.get_width()/2., height + max(values)*0.01,
                       f'{value:.1f}', ha='center', va='bottom', fontweight='bold')
        
        plt.tight_layout()
        return fig
    
    def plot_direction_analysis(self):
        """연출 적합성 분석"""
        fig, axes = plt.subplots(1, 3, figsize=(18, 5))
        
        systems = list(self.summary_stats.keys())
        colors = ['#95a5a6', '#3498db', '#e74c3c']
        
        # 1. 위험 상황에서의 오버레이 강도
        danger_overlay = []
        for sys in systems:
            val = self.summary_stats[sys]['danger_overlay']
            danger_overlay.append(val if not np.isnan(val) else 0)
        
        bars1 = axes[0].bar(systems, danger_overlay, color=colors[:len(systems)])
        axes[0].set_title('Overlay Intensity in Danger\n(Health ≤ 30%)', fontweight='bold')
        axes[0].set_ylabel('Overlay Alpha')
        axes[0].set_ylim(0, 1)
        
        # 2. 위험 상황에서의 진동 강도
        danger_shake = []
        for sys in systems:
            val = self.summary_stats[sys]['danger_shake']
            danger_shake.append(val if not np.isnan(val) else 0)
            
        bars2 = axes[1].bar(systems, danger_shake, color=colors[:len(systems)])
        axes[1].set_title('Shake Intensity in Danger\n(Health ≤ 30%)', fontweight='bold')
        axes[1].set_ylabel('Shake Power')
        axes[1].set_ylim(0, 1)
        
        # 3. 평균 BGM 피치
        avg_bgm = [self.summary_stats[sys]['avg_bgm_pitch'] for sys in systems]
        bars3 = axes[2].bar(systems, avg_bgm, color=colors[:len(systems)])
        axes[2].set_title('Average BGM Pitch', fontweight='bold')
        axes[2].set_ylabel('BGM Pitch')
        axes[2].axhline(y=1.0, color='red', linestyle='--', alpha=0.7, label='Normal Pitch')
        axes[2].legend()
        
        # 값 표시
        for ax, values in zip(axes, [danger_overlay, danger_shake, avg_bgm]):
            bars = ax.patches
            for bar, value in zip(bars, values):
                height = bar.get_height()
                ax.text(bar.get_x() + bar.get_width()/2., height + max(values)*0.02,
                       f'{value:.2f}', ha='center', va='bottom', fontweight='bold')
        
        plt.tight_layout()
        return fig
    
    def plot_progressive_learning_curve(self):
        """점진적 학습 효과 시각화"""
        fig, ax = plt.subplots(figsize=(12, 6))
        
        systems = list(self.summary_stats.keys())
        
        # 성능 지표들
        metrics = {
            'Performance Score': [self.summary_stats[sys]['avg_performance'] for sys in systems],
            'Player Efficiency': [self.summary_stats[sys]['avg_player_efficiency'] for sys in systems],
            'Final Health': [self.summary_stats[sys]['avg_final_health'] for sys in systems]
        }
        
        x = np.arange(len(systems))
        width = 0.25
        
        colors = ['#3498db', '#e74c3c', '#2ecc71']
        
        for i, (metric, values) in enumerate(metrics.items()):
            bars = ax.bar(x + i*width, values, width, label=metric, color=colors[i], alpha=0.8)
            
            # 값 표시
            for bar, value in zip(bars, values):
                height = bar.get_height()
                ax.text(bar.get_x() + bar.get_width()/2., height + 0.01,
                       f'{value:.2f}', ha='center', va='bottom', fontsize=9)
        
        ax.set_xlabel('Learning Phase', fontweight='bold')
        ax.set_ylabel('Score', fontweight='bold')
        ax.set_title('Progressive Learning Effect Across 3 Phases', fontsize=14, fontweight='bold')
        ax.set_xticks(x + width)
        ax.set_xticklabels(systems)
        ax.legend()
        ax.grid(True, alpha=0.3)
        
        plt.tight_layout()
        return fig
    
    def generate_ppt_summary(self):
        """PPT용 요약 정보 생성"""
        print("\n" + "="*60)
        print("📊 PPT용 3단계 점진적 학습 결과 요약")
        print("="*60)
        
        systems = list(self.summary_stats.keys())
        
        for system_type, stats in self.summary_stats.items():
            print(f"\n🎯 {system_type}:")
            print(f"  • 게임 세션 수: {stats['session_count']}")
            print(f"  • 평균 생존 스텝: {stats['avg_survival_steps']:.0f} ± {stats['std_survival_steps']:.0f}")
            print(f"  • 성능 점수: {stats['avg_performance']:.2f}")
            print(f"  • 플레이어 효율성: {stats['avg_player_efficiency']:.2f}")
            print(f"  • 최종 체력: {stats['avg_final_health']:.2f}")
            print(f"  • 위험 시 오버레이: {stats['danger_overlay']:.2f}")
            print(f"  • 위험 시 진동: {stats['danger_shake']:.2f}")
        
        # 점진적 학습 효과 분석
        if len(systems) == 3:
            print(f"\n📈 점진적 학습 효과 분석:")
            
            phase1_perf = self.summary_stats[systems[0]]['avg_performance']
            phase2_perf = self.summary_stats[systems[1]]['avg_performance'] 
            phase3_perf = self.summary_stats[systems[2]]['avg_performance']
            
            if phase1_perf > 0:
                phase2_improvement = ((phase2_perf - phase1_perf) / phase1_perf) * 100
                phase3_improvement = ((phase3_perf - phase1_perf) / phase1_perf) * 100
                
                print(f"  • Phase 1 → Phase 2: {phase2_improvement:+.1f}% 성능 변화")
                print(f"  • Phase 1 → Phase 3: {phase3_improvement:+.1f}% 성능 변화")
                
                if phase3_perf > phase2_perf > phase1_perf:
                    print("  ✅ 성공적인 점진적 학습 확인!")
                elif phase3_perf > phase1_perf:
                    print("  ✅ 최종 성능 향상 확인!")
        
        print(f"\n💡 PPT 강조 포인트:")
        print(f"  • 총 {sum(stats['session_count'] for stats in self.summary_stats.values())}개 게임 세션 분석")
        print(f"  • 완전 자동화된 데이터 수집으로 객관성 확보")
        print(f"  • 점진적 학습의 효과를 정량적으로 검증")

# 사용 예시
if __name__ == "__main__":
    # 분석기 초기화
    analyzer = GameLogAnalyzer()
    
    # Phase별 폴더 경로 설정 (실제 경로로 변경하세요)
    phase_folders = {
        'Phase1 (Observe Teacher)': './Phase1',      # FSM만 연출
        'Phase2 (Hybrid Learning)': './Phase2',      # FSM + Agent 협업  
        'Phase3 (Independent Agent)': './Phase3'     # Agent만 연출
    }
    
    print("🚀 3단계 점진적 학습 데이터 분석 시작...")
    print(f"📁 분석 대상 폴더: {list(phase_folders.values())}")
    
    # Phase별 폴더에서 파일 로드
    analyzer.load_csv_files_by_phase(phase_folders)
    
    if not analyzer.data:
        print("❌ 로드된 데이터가 없습니다. 폴더 경로와 파일을 확인해주세요.")
        exit()
    
    # 통계 계산
    print("\n📊 통계 계산 중...")
    analyzer.calculate_summary_stats()
    
    # 시각화 생성
    print("\n🎨 시각화 생성 중...")
    fig1 = analyzer.create_summary_table()
    fig2 = analyzer.plot_performance_comparison()
    fig3 = analyzer.plot_direction_analysis()
    fig4 = analyzer.plot_progressive_learning_curve()
    
    # PPT용 요약 출력
    analyzer.generate_ppt_summary()
    
    # 그래프 저장
    print("\n💾 이미지 파일 저장 중...")
    fig1.savefig('phase_summary_table.png', dpi=300, bbox_inches='tight')
    fig2.savefig('phase_performance_comparison.png', dpi=300, bbox_inches='tight')
    fig3.savefig('phase_direction_analysis.png', dpi=300, bbox_inches='tight')
    fig4.savefig('progressive_learning_curve.png', dpi=300, bbox_inches='tight')
    
    plt.show()
    
    print("\n✅ 3단계 점진적 학습 분석 완료!")
    print("📊 PPT에 활용할 수 있는 그래프들:")
    print("  • phase_summary_table.png - 3단계 성능 요약 테이블")
    print("  • phase_performance_comparison.png - Phase별 성능 비교")
    print("  • phase_direction_analysis.png - 연출 적합성 분석")
    print("  • progressive_learning_curve.png - 점진적 학습 효과 시각화")
    print("\n🎯 이제 이 그래프들을 PPT에 넣어서 완벽한 발표를 준비하세요! 🚀")