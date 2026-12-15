# Optional AI webcam monitoring

Set `WebcamMonitoring__Enabled=true` on the API and restart it to offer webcam monitoring. The API setting defaults to `false`. With the feature enabled, students see **Enable camera** during active attempts. Each student chooses whether to turn it on and can turn it off at any time. Use HTTPS for the frontend and API outside localhost. Keep request-body logging and capture disabled for the webcam frame route on the API and any proxy.

The API ships OpenCvSharp native DNN support for Windows x64 and Linux x64. Windows requires the x64 Visual C++ runtime. The full native Linux package requires a supported glibc environment and its documented system libraries. The YuNet weights and MIT license travel with the API build and publish output. [OpenCvSharp runtime requirements](https://github.com/shimat/opencvsharp)

## Data flow

- React requests video-only permission on click and renders a local live preview. It sends a 320 × 240 JPEG about every four seconds while the stream is active, with at most one request in flight and an eight-second request timeout.
- The C# service runs the bundled YuNet ONNX model on CPU. It uses one model instance per API process and rejects excess concurrent inference requests so exam traffic can continue. Its response contains a count and a state.
- PostgreSQL reuses `ExamActivityLogs` for changes between one face, no face, multiple faces, and camera disconnected. Each row uses the existing attempt ID, type, and server timestamp. The examiner sees the events under **Examinations → Activity** and can click **Refresh**. Camera disconnection comes from the browser. Face states come from the API.
- The API holds frames only for request processing and disposes the native image buffers after inference. It stores zero images, video, audio, embeddings, or identities. Camera permission denial and model errors do not produce face observations. The browser displays feedback and the examination proceeds. Submitting, reaching the deadline, leaving the attempt, or choosing **Turn off camera** ends capture.
- Webcam detection is based on sampled frames and can miss faces in poor lighting, at an angle, or at a distance. Staff review the observations. Grades and exam submission are independent of webcam status.

## API

| Student endpoint | Behavior |
| --- | --- |
| `GET /api/webcam-monitoring` | Returns `{ enabled }` so React can show the opt-in control. |
| `POST /api/attempts/{id}/webcam/frame` | Accepts a JPEG body up to 96 KiB and returns `{ state, faceCount }`. |
| `POST /api/attempts/{id}/webcam/disconnected` | Accepts a browser-reported stream loss and returns 204. |

Both POST routes require an owned, active attempt and the feature flag. The existing examiner activity endpoint returns the webcam events alongside browser activity.

## Judge demo in Hinglish

1. Student account se active exam open karo. **Enable camera** dabao aur browser mein **Allow** karo. Preview sirf student ke browser mein dikhta hai.
2. Bolo, “React roughly har chaar second mein ek chhota frame .NET API ko bhejta hai. Hamari C# service OpenCvSharp se YuNet ONNX ko CPU par chala kar faces count karti hai.”
3. Pehle camera ke saamne akele raho. Phir frame se bahar jao aur next check tak wait karo. **No face detected** dikhega. Kisi consenting volunteer ko frame mein lao aur next check par **Multiple faces detected** dikhao.
4. USB webcam use kar rahe ho to usse unplug karo. **Camera disconnected** dikhega. Camera permission deny karke bhi dikha sakte ho ki exam continue hota hai.
5. Examiner account mein **Examinations → Activity → Refresh** kholo. Bolo, “PostgreSQL mein sirf event type, time aur attempt reference save hote hain. Video record nahi hota, face ki identity check nahi hoti, aur marks automatically change nahi hote.”

## Regression checks

Run `dotnet test --project tests/ExamSphere.Api.Tests`. For `dotnet test --project tests/ExamSphere.Api.IntegrationTests`, point `EXAMSPHERE_TEST_CONNECTION` and `EXAMSPHERE_TEST_ADMIN_CONNECTION` to a **disposable** PostgreSQL test instance and database named `examsphere_backend_hardening_test`. Those tests reset their test tables. The webcam test sends real images with zero, one, and two faces through the API and checks the persisted events. From `frontend`, run `npm ci`, `npm run lint`, and `npm run build`.

On Windows x64, 34 unit tests and 14 isolated PostgreSQL integration tests passed. The frontend passed lint and build. EF reported no pending schema changes. The published API included the model, upstream license, and native OpenCvSharp runtime.

A headless Edge run fed public-domain test images through a controlled video stream. It confirmed the preview, CPU inference results of zero, one, and two faces, and all four webcam states in Examiner Activity. It also covered permission denial, a temporary inference error and recovery, turning the camera off, saving an answer, and submitting an exam. Camera loss was exercised through the browser track-ended event. Physical webcam hardware was outside this run.
