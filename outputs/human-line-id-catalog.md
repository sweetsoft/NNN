## 追加：Timeline Human Line ID対応表（2026-11-23）

Human Line Markerも数字のStep Index / Line Indexではなく、Inspectorの **Line ID** で指定する方式へ移行しました。以下はUnityに存在する確定台詞10件のIDです。上記v1.3のセリフ案を採用したり、既存台詞を上書きしたりする変更ではありません。

| Shot | Line ID | 現行の確定Human Line |
| --- | --- | --- |
| D01 | `D01_SATO_FRIENDLY_CAT` | ……人懐っこいな |
| D01 | `D01_SATO_TIME_TO_GO_HOME` | ……そろそろ帰らないと |
| D02（D02/D03共通Scene） | `D02_SATO_RECOGNIZE_CAT` | あ、昨日の猫 |
| D03（D02/D03共通Scene） | `D03_SATO_FOLLOWING_ME` | ……ついてくるの？ |
| D11 | `D11_SATO_WAIT` | え、ちょっと |
| D12 | `D12_SATO_WHAT_NOW` | ……どうしよう |
| D13 | `D13_SATO_BASIC_SUPPLIES` | とりあえず、これくらいあれば…… |
| D15 | `D15_SATO_STAYING_HERE` | 帰る気、ないのかな |
| L02（L01〜L03共通Scene） | `L02_SATO_WORKSPACE` | そこは仕事するところ |
| L03（L01〜L03共通Scene） | `L03_SATO_BACK_AGAIN` | ……また来た |

- IDは固定値です。文章やStepの順番を変更しても同じ台詞のIDを維持します。
- 検索範囲は現在のEventId / SceneId内。別SceneのID、不明ID、重複IDは表示しません。
- 初接触TimelineのHuman Line Marker 2件は移行済み。表示時刻、End Mode、入力待ち解除時の消去は変更していません。
- 未移行Asset用の数字は内部に保持しますが、通常Inspectorには表示しません。
- 台本のその他のHuman Line案は現行データに未登録のため、使用可能IDとして割り当てていません。新規採用時にPresentationLineへ一意なLine IDを設定します。
