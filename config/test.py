import yaml

# 사용자 제공 경로 설정
input_file_path = 'C:/Users/kym/My project (7)/config/ppo_config.yaml'  # 기존 YAML 파일 경로
output_file_path = 'C:/Users/kym/My project (7)/config/ppo_config.yaml'  # UTF-8로 저장할 YAML 파일 경로

# 기존 YAML 파일 읽기
with open(input_file_path, 'r', encoding='ISO-8859-1') as file:  # 기존 인코딩 방식으로 읽기
    data = yaml.safe_load(file)  # YAML 파일 읽기

# UTF-8로 새로운 YAML 파일에 저장하기
with open(output_file_path, 'w', encoding='utf-8') as file:
    yaml.dump(data, file, allow_unicode=True)  # 데이터를 UTF-8로 저장

print(f"YAML 파일이 UTF-8로 저장되었습니다: {output_file_path}")
