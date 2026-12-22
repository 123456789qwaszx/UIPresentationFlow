# UI Presentation Flow

`com.ked.ui-presentation-flow`는 Unity uGUI와 TMP를 사용하는 화면 전환, 스타일, 현지화 및 제작 도구를 제공한다.

- 게임 코드는 `UIPresentationFlow.Runtime`을 참조한다.
- 에디터 도구는 `UIPresentationFlow.Editor`를 참조한다.
- 화면 스크립트가 패키지에 있으면 `new UIScreenUnits(sourceScreens, sourceCommon).WithOutput(outputScreens, outputCommon)`으로 열고, 산출물은 프로젝트의 `Assets` 아래에 저장한다.
- 같은 프로젝트 안에서 스크립트와 프리팹을 함께 관리할 때는 기존 `UIScreenUnits` 생성자만 사용한다.

원본 저장소의 데모와 해당 데모의 UI Kit는 패키지에 포함하지 않는다.
