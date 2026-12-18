#include <Adafruit_NeoPixel.h>
#define RING_PIN 11
#define NUM_LEDS 90
const int dirPin = 6;
const int stepPin = 3;
// enable pin
const int enPin = 8;

// need to make arduino take the python input so i can sync the degrees it turns
// also want to add color changes in the scanning process

const int STEPS[9] = {6, 5, 6, 5, 6, 5, 6, 5, 6};
int moveCount = 0;

Adafruit_NeoPixel ring(NUM_LEDS, RING_PIN, NEO_GRB + NEO_KHZ800);

void setLight(uint32_t color) {
  ring.fill(color);
  ring.show();
}

void moveNext() {
  for (int i = 0; i < STEPS[moveCount]; i++) {
    digitalWrite(stepPin, HIGH);
    delayMicroseconds(1000);
    digitalWrite(stepPin, LOW);
    delayMicroseconds(1000);
  }
  moveCount++;
  if (moveCount == 9) moveCount = 0;
}

void setup() {
  Serial.begin(9600);

  ring.begin();
  ring.setBrightness(20);
  setLight(ring.Color(255, 200, 120)); // cream

  pinMode(stepPin, OUTPUT);
  pinMode(dirPin, OUTPUT);
  pinMode(enPin, OUTPUT);
  digitalWrite(enPin, LOW);
  digitalWrite(dirPin, HIGH);

  // signal to python script
  Serial.println("READY");
}

// AI generated connector to the python script
void loop() {
  if (!Serial.available()) return;
  char c = Serial.read();

  if (c == 'm') {
    moveNext();
    Serial.println("DONE");
  } else if (c == 'r') {
    moveCount = 0;
    Serial.println("OK");
  }
}
