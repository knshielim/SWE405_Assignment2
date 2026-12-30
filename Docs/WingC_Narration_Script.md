# Narasi Aria untuk Wing C

Suara: **Aria (US)**, sama seperti Wing A.

1. Buat satu mp3 per baris. Nama file harus persis seperti kolom pertama, misalnya `Welcome.mp3`.
2. Taruh semuanya di `Assets/_Greenhouse/WingC_Nursery/Audio/Voice/`.
3. Di Unity, buka scene `WingC_Level3`, pilih objek yang punya komponen `NurseryVoice`, lalu pasang mp3-nya ke kolom `clip` pada baris dengan `id` yang sama. Lakukan juga di main scene.

Semua 79 mp3 dibuat pada 25 Des 2026 dari teks di bawah. Kalau sebuah kalimat berubah, buat ulang mp3-nya.

Selama mp3-nya belum ada, teks tetap muncul di layar.

## Cerita (teks bawah, dalam tanda kutip)

Diputar saat kejadiannya terjadi, dan langsung berhenti begitu pemain lanjut atau isinya tidak benar lagi. Jangan tulis instruksi di sini. Teksnya ada di komponen `NurseryVoice` (daftar `lines`) di scene.

| Nama file | Teks |
|---|---|
| `Welcome.mp3` | Welcome to the Seed and Growth Nursery. Today you will grow one seed until it blooms. |
| `Wrong_Pea.mp3` | That is a pea. It is round and green. Look for stripes. |
| `Wrong_Tomato.mp3` | That is a tomato seed. It is flat and pale. Look for stripes. |
| `Right_Seed.mp3` | Yes, a sunflower seed: striped, and pointed at one end. |
| `Wrong_Sand.mp3` | Water runs straight through sand, so the seed would dry out. |
| `Wrong_Clay.mp3` | Clay packs tight, so roots get very little air. |
| `Right_Soil.mp3` | Right. Potting mix holds water and still has air gaps. |
| `Right_Plant.mp3` | In it goes, about two centimetres deep. |
| `Intro_Water.mp3` | The seed is asleep. It needs water to wake up. |
| `Water_Nearly.mp3` | Nearly there. |
| `Wrong_Flooded.mp3` | Too much. Water fills the air gaps, and the seed cannot get oxygen. |
| `Water_Drained.mp3` | Drained. Try again with a little less. |
| `Water_NothingToDrain.mp3` | There is nothing to drain right now. |
| `Right_Water.mp3` | Just right. The root comes out first, then the shoot. |
| `Intro_Lamp.mp3` | A green shoot needs light to make food. |
| `Right_Lamp.mp3` | Light on. Now the leaves can make food, and the roots spread to find more water. |
| `Wrong_OrderFirst.mp3` | Not yet. Every plant starts from something smaller. |
| `Wrong_Order.mp3` | Not that one. Look at the height and the leaves. What comes just before it? |
| `Right_Order.mp3` | Seed, sprout, seedling, young plant, flowering plant. Perfect order. |
| `Right_Quiz.mp3` | Well done. Your sunflower is in bloom! Now the rest of the nursery needs you. |
| `Intro_Climate.mp3` | At the back, the air is too hot and too dry for the plants. |
| `Climate_TempRight.mp3` | A good temperature. Now the air needs water. |
| `Climate_HumidRight.mp3` | The air is moist enough now. |
| `Wrong_TooCold.mp3` | Cold air slows the plants down. |
| `Wrong_TooDamp.mp3` | Too damp. Mould likes wet air. |
| `Right_Climate.mp3` | In air like this, leaves stay cool and do not dry out. |
| `Intro_Repot.mp3` | These seedlings are too crowded. Each one needs its own pot. |
| `Repot_One.mp3` | Good. Its roots have room now. |
| `Repot_Two.mp3` | One more. |
| `Wrong_PotFull.mp3` | This pot already has a plant. |
| `Right_Repot.mp3` | Now every seedling gets its own water, light and food. |
| `Intro_Doctor.mp3` | Three plants are sick. The leaves and the soil show you why. |
| `Wrong_Wilted.mp3` | Not that. The leaves hang down. Look at the soil: it is dry and cracked. |
| `Wrong_Pale.mp3` | Not that. This plant is pale, tall and thin. It is stretching to find something. |
| `Wrong_Soggy.mp3` | Not that. The soil is soaking wet and the leaves turn yellow. The roots cannot breathe. |
| `Right_Wilted.mp3` | Yes, it was thirsty. Water fills the leaves, and they stand up again. |
| `Right_Pale.mp3` | Yes, it was reaching for light. Now it can make food and turn green. |
| `Right_Soggy.mp3` | Yes. Dry soil has air gaps, so the roots can breathe again. |
| `Right_Doctor.mp3` | All three will recover. You read the signs like a real gardener. |
| `Intro_Delivery.mp3` | Three customers are waiting for their plants. |
| `Wrong_Delivery.mp3` | Not this one. Read the card again, then look at the leaves, the bud and the petals. |
| `Right_Delivery.mp3` | All three orders are right. The cart is ready to go. |
| `Finale.mp3` | Your sunflower is in bloom, and the whole nursery with it. You finished Level 3. Well done! |

## Task (teks atas)

Dibacakan persis seperti tulisan di layar, saat tidak ada cerita. Berhenti begitu task berganti. Teksnya ada di `Scripts/NurserySteps.cs` (`Says`).

| Nama file | Teks |
|---|---|
| `Do_Start.mp3` | Press the Start sign. |
| `Do_Seed.mp3` | Open the drawers and pick up the striped seed. |
| `Do_SeedLetGo.mp3` | Let go of the seed. It will wait in the brass dish. |
| `Do_Soil.mp3` | Choose the best soil for your seed. |
| `Do_SeedTake.mp3` | Take the seed from the brass dish. |
| `Do_SeedDrop.mp3` | Drop the seed into the cup beside the big tank. |
| `Do_Watch.mp3` | Watch the tank. |
| `Do_Can.mp3` | Take the watering can. |
| `Do_Pour.mp3` | Pour water into the brass funnel until the gauge is green. |
| `Do_Refill.mp3` | The can is empty. Hold it under the tap. |
| `Do_StopPouring.mp3` | Green! Stop pouring. |
| `Do_Drain.mp3` | Turn the red drain valve to let the water out. |
| `Do_DrainWait.mp3` | Wait until the water is gone. |
| `Do_Lamp.mp3` | Pull the lever of the grow lamp. |
| `Do_StagePick.mp3` | Pick up a growth stage. Seed first, flower last. |
| `Do_StagePut.mp3` | Put it on the right plinth. Seed first, flower last. |
| `Do_Quiz.mp3` | Press the quiz sign near the door. |
| `Do_Answer.mp3` | Answer the three questions. |
| `Do_AirGo.mp3` | Walk past the tank to the window crank. |
| `Do_AirOpen.mp3` | Too hot. Turn the crank to open the window. |
| `Do_AirClose.mp3` | The window is open too far. Turn the crank again. |
| `Do_AirBottle.mp3` | Too dry. Take the spray bottle. |
| `Do_AirSpray.mp3` | Spray over the plants until Humidity is green. |
| `Do_AirDamp.mp3` | Stop spraying and wait until Humidity is green. |
| `Do_AirStop.mp3` | Humidity is green. Stop spraying. |
| `Do_AirWait.mp3` | Wait until Temperature is green too. |
| `Do_AirGood.mp3` | Both are green. Just right! |
| `Do_Trowel.mp3` | Take the trowel. |
| `Do_Lift.mp3` | Hold the trowel still on a seedling to lift it. |
| `Do_Pot.mp3` | Hold it still over an empty pot to plant it. |
| `Do_Cure.mp3` | Pick up what one of the sick plants needs. |
| `Do_CureGive.mp3` | Hold it over the plant that needs it. |
| `Do_CartPick.mp3` | Read the order cards and pick up a plant that fits. |
| `Do_CartPut.mp3` | Put it on the cart, under the card it fits. |
| `Do_LastQuiz.mp3` | Press the quiz sign behind the tank. |
