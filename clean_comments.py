# -*- coding: utf-8 -*-
"""Clean corrupted Korean comments from C# files"""

import re
from pathlib import Path

CODES_PATH = Path(r'C:/Users/kym/FSMRL/Assets/UndeadSurvivor/Codes')

# XML comments for major classes
CLASS_DOCS = {
    'GameDirectorFSM.cs': '''/// <summary>
/// FSM-based game director controlling visual and audio effects.
/// 3-state system: Normal, Danger, Critical based on player health.
/// Optimized with 30Hz update rate for performance.
/// </summary>''',
    
    'GameAgent.cs': '''/// <summary>
/// ML-Agents implementation for learning game direction.
/// 3 learning modes: Observe Teacher, Learn from Teacher, Independent Agent.
/// Uses PPO with 17 observations and 3 continuous actions.
/// </summary>''',
    
    'GameManager.cs': '''/// <summary>
/// Core game manager handling player state, enemies, and game flow.
/// Integrates with both FSM and ML-Agents systems.
/// </summary>''',
    
    'Player.cs': '''/// <summary>
/// Player controller with movement, combat, and health systems.
/// </summary>''',
    
    'ScreenOverlay.cs': '''/// <summary>
/// Screen overlay controller with priority system.
/// Controlled by FSM or ML-Agent based on game mode.
/// </summary>''',
    
    'AudioManager.cs': '''/// <summary>
/// Audio system with dynamic BGM pitch control.
/// </summary>''',
    
    'AgentLogger.cs': '''/// <summary>
/// Data logging system for ML-Agents experiments.
/// Records CSV files per game session for analysis.
/// </summary>''',
}

def is_corrupted(text):
    """Check if text contains corrupted encoding"""
    # Check for common Korean corruption patterns
    if re.search(r'[��]{2,}', text):
        return True
    # Check for non-ASCII, non-Korean characters
    for char in text:
        code = ord(char)
        # Corrupted if: high-bit but not in Korean Unicode range
        if 0x80 <= code < 0xAC00 or code > 0xD7A3:
            if code > 127:  # Not ASCII
                return True
    return False

def clean_file(filepath):
    """Clean one file"""
    try:
        # Read with error handling
        with open(filepath, 'r', encoding='utf-8', errors='ignore') as f:
            lines = f.readlines()
        
        # Clean lines
        cleaned = []
        removed = 0
        
        for line in lines:
            # Skip comment-only lines with corruption
            stripped = line.strip()
            if stripped.startswith('//'):
                if is_corrupted(stripped):
                    removed += 1
                    continue
            
            # For mixed lines (code + comment)
            if '//' in line:
                code_part = line[:line.index('//')]
                comment_part = line[line.index('//'):]
                
                if is_corrupted(comment_part):
                    # Keep only code part if non-empty
                    if code_part.strip():
                        cleaned.append(code_part.rstrip() + '\n')
                        removed += 1
                    else:
                        removed += 1
                    continue
            
            cleaned.append(line)
        
        # Add class documentation
        filename = filepath.name
        if filename in CLASS_DOCS:
            # Find class definition line
            for i, line in enumerate(cleaned):
                if 'public class ' + filename.replace('.cs', '') in line:
                    # Insert doc comment before class
                    cleaned.insert(i, CLASS_DOCS[filename] + '\n')
                    break
        
        # Write back
        with open(filepath, 'w', encoding='utf-8-sig', newline='') as f:
            f.writelines(cleaned)
        
        return removed
        
    except Exception as e:
        print(f"ERROR {filepath.name}: {e}")
        return 0

def main():
    """Process all files"""
    files = list(CODES_PATH.glob('*.cs'))
    
    print("="*60)
    print(f"Processing {len(files)} C# files")
    print("="*60)
    
    total_removed = 0
    for f in sorted(files):
        removed = clean_file(f)
        if removed > 0:
            print(f"✓ {f.name:<30} removed {removed:>3} lines")
            total_removed += removed
        else:
            print(f"  {f.name:<30} clean")
    
    print("="*60)
    print(f"Total: {total_removed} corrupted lines removed")
    print(f"All files saved as UTF-8 with BOM")
    print("="*60)

if __name__ == '__main__':
    main()
