// Window-only lossless frame sampler for Gallery parity diagnostics.
// Build with MSVC /std:c++20 and the Windows SDK, linking d3d11, windowsapp, windowscodecs and ole32.
#include <windows.h>
#include <d3d11.h>
#include <wincodec.h>
#include <windows.graphics.capture.interop.h>
#include <windows.graphics.directx.direct3d11.interop.h>
#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.Graphics.Capture.h>
#include <winrt/Windows.Graphics.DirectX.Direct3D11.h>
#include <chrono>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <mutex>
#include <thread>
#include <vector>
using namespace winrt;
using namespace winrt::Windows::Graphics::Capture;
using namespace winrt::Windows::Graphics::DirectX;
using namespace winrt::Windows::Graphics::DirectX::Direct3D11;
namespace fs = std::filesystem;
struct Pixels { int64_t time; std::vector<BYTE> bgra; };

void png(IWICImagingFactory* factory, const fs::path& path, const Pixels& pixels, UINT w, UINT h)
{
    com_ptr<IWICStream> stream;
    check_hresult(factory->CreateStream(stream.put()));
    check_hresult(stream->InitializeFromFilename(path.c_str(), GENERIC_WRITE));
    com_ptr<IWICBitmapEncoder> encoder;
    check_hresult(factory->CreateEncoder(GUID_ContainerFormatPng, nullptr, encoder.put()));
    check_hresult(encoder->Initialize(stream.get(), WICBitmapEncoderNoCache));
    com_ptr<IWICBitmapFrameEncode> frame;
    check_hresult(encoder->CreateNewFrame(frame.put(), nullptr));
    check_hresult(frame->Initialize(nullptr));
    check_hresult(frame->SetSize(w,h));
    auto format = GUID_WICPixelFormat32bppBGRA;
    check_hresult(frame->SetPixelFormat(&format));
    if (format != GUID_WICPixelFormat32bppBGRA) throw hresult_error(E_FAIL, L"PNG encoder did not accept BGRA");
    check_hresult(frame->WritePixels(h, w*4, w*h*4, const_cast<BYTE*>(pixels.bgra.data())));
    check_hresult(frame->Commit());
    check_hresult(encoder->Commit());
}

int wmain(int argc, wchar_t** argv)
try {
    if (argc != 9) {
        std::wcerr << L"Usage: capture-gallery-window HWND PID X Y WIDTH HEIGHT DURATION_MS NEW_OUTPUT_DIR\n";
        return 2;
    }
    init_apartment();
    auto hwnd = reinterpret_cast<HWND>(std::stoull(argv[1], nullptr, 0));
    const auto pid = std::stoul(argv[2]);
    const int x = std::stoi(argv[3]), y = std::stoi(argv[4]), w = std::stoi(argv[5]), h = std::stoi(argv[6]);
    const int ms = std::stoi(argv[7]);
    const fs::path out(argv[8]);
    if (x < 0 || y < 0 || w <= 0 || h <= 0 || w > 4096 || h > 4096 || 1LL*w*h > 300000 || ms < 250 || ms > 5000 || fs::exists(out))
        throw hresult_error(E_INVALIDARG, L"Crop, duration, or fresh output directory is invalid");
    DWORD actualPid{};
    wchar_t title[128]{};
    GetWindowThreadProcessId(hwnd, &actualPid);
    GetWindowTextW(hwnd, title, ARRAYSIZE(title));
    const std::wstring_view name(title);
    bool allowed = name == L"WinUI Gallery" || name == L"AwA parity - ToggleSwitch" || name == L"AwA.FluentUI Gallery";
    bool verifiedAvaloniaFixturePopup = false;
    if (name.empty() && actualPid == pid)
    {
        const auto owner = GetWindow(hwnd, GW_OWNER);
        DWORD ownerPid{};
        wchar_t popupClass[128]{}, ownerTitle[128]{};
        if (owner && GetWindowThreadProcessId(owner, &ownerPid) && ownerPid == pid && GetWindow(owner, GW_OWNER) == nullptr)
        {
            GetClassNameW(hwnd, popupClass, ARRAYSIZE(popupClass));
            GetWindowTextW(owner, ownerTitle, ARRAYSIZE(ownerTitle));
            const std::wstring_view popupName(popupClass);
            verifiedAvaloniaFixturePopup = popupName.size() == 45 && popupName.starts_with(L"Avalonia-") &&
                (std::wstring_view(ownerTitle) == L"AwA Avalonia Combo Appearance Acceptance" ||
                    std::wstring_view(ownerTitle) == L"AwA Avalonia TeachingTip Appearance Acceptance");
        }
    }
    bool verifiedAvaloniaSaveDialog = false;
    if (name == L"Save your work?" && actualPid == pid)
    {
        const auto owner = GetWindow(hwnd, GW_OWNER);
        DWORD ownerPid{};
        wchar_t ownerTitle[128]{};
        if (owner && GetWindowThreadProcessId(owner, &ownerPid) && ownerPid == pid)
        {
            GetWindowTextW(owner, ownerTitle, ARRAYSIZE(ownerTitle));
            verifiedAvaloniaSaveDialog = std::wstring_view(ownerTitle) == L"AwA Avalonia ContentDialog Appearance Acceptance";
        }
    }
    if (!allowed && (name == L"AwA Avalonia Muted Player Acceptance" || name == L"AwA Avalonia Muted Picker Acceptance" || name == L"AwA Avalonia Combo Appearance Acceptance" || name == L"AwA Avalonia Button Appearance Acceptance" || name == L"AwA Avalonia ToggleSwitch Appearance Acceptance" || name == L"AwA Avalonia Pivot Appearance Acceptance" || name == L"AwA Avalonia CheckBox Appearance Acceptance" || name == L"AwA Avalonia RadioButton Appearance Acceptance" || name == L"AwA Avalonia SplitView Appearance Acceptance" || name == L"AwA Avalonia MenuFlyout Appearance Acceptance" || name == L"AwA Avalonia Swipe Appearance Acceptance" || name == L"AwA Avalonia FlipView Appearance Acceptance" || verifiedAvaloniaSaveDialog || verifiedAvaloniaFixturePopup) && actualPid == pid)
    {
        // This is the opt-in, silent, project-fixture window, not the ordinary Avalonia Gallery.
        HANDLE process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, FALSE, actualPid);
        if (process)
        {
            wchar_t module[MAX_PATH]{};
            DWORD length = ARRAYSIZE(module);
            if (QueryFullProcessImageNameW(process, 0, module, &length))
            {
                const std::wstring_view exe(module, length);
                const auto separator = exe.find_last_of(L"\\/");
                const auto leaf = separator == std::wstring_view::npos ? exe : exe.substr(separator + 1);
                allowed = leaf == L"AwA.FluentUI.Avalonia.Gallery.exe";
            }
            CloseHandle(process);
        }
    }
    if (!allowed && name == L"Pop-upHost")
    {
        // WinUI's windowed list popup is not in captures of the owner's main HWND.
        // Restrict it to this process and to a window owned by the official Gallery.
        wchar_t popupClass[128]{}, ownerName[128]{}, ownerClass[128]{};
        const auto owner = GetWindow(hwnd, GW_OWNER);
        DWORD ownerPid{};
        if (owner && GetWindowThreadProcessId(owner, &ownerPid) && ownerPid == pid)
        {
            GetClassNameW(hwnd, popupClass, ARRAYSIZE(popupClass));
            GetClassNameW(owner, ownerClass, ARRAYSIZE(ownerClass));
            GetWindowTextW(owner, ownerName, ARRAYSIZE(ownerName));
            allowed = std::wstring_view(popupClass) == L"Microsoft.UI.Content.PopupWindowSiteBridge" &&
                std::wstring_view(ownerClass) == L"WinUIDesktopWin32WindowClass" &&
                std::wstring_view(ownerName) == L"WinUI Gallery";
        }
    }
    if (actualPid != pid || !IsWindowVisible(hwnd) || IsIconic(hwnd) || !allowed)
        throw hresult_error(E_INVALIDARG, L"Expected a visible Gallery HWND or its verified native popup");
    if (!GraphicsCaptureSession::IsSupported()) throw hresult_error(E_NOTIMPL, L"Graphics Capture is not supported");

    auto factory = get_activation_factory<GraphicsCaptureItem, IGraphicsCaptureItemInterop>();
    GraphicsCaptureItem item{nullptr};
    check_hresult(factory->CreateForWindow(hwnd, guid_of<GraphicsCaptureItem>(), put_abi(item)));
    const auto size = item.Size();
    if (int64_t{x}+w > size.Width || int64_t{y}+h > size.Height)
        throw hresult_error(E_INVALIDARG, L"Crop is outside the capture item");
    com_ptr<ID3D11Device> dev;
    com_ptr<ID3D11DeviceContext> context;
    check_hresult(D3D11CreateDevice(nullptr,D3D_DRIVER_TYPE_HARDWARE,nullptr,D3D11_CREATE_DEVICE_BGRA_SUPPORT,
        nullptr,0,D3D11_SDK_VERSION,dev.put(),nullptr,context.put()));
    com_ptr<::IInspectable> inspectable;
    check_hresult(CreateDirect3D11DeviceFromDXGIDevice(dev.as<IDXGIDevice>().get(),inspectable.put()));
    auto winDevice = inspectable.as<IDirect3DDevice>();

    D3D11_TEXTURE2D_DESC desc{};
    desc.Width=w; desc.Height=h; desc.MipLevels=1; desc.ArraySize=1; desc.Format=DXGI_FORMAT_B8G8R8A8_UNORM;
    desc.SampleDesc.Count=1; desc.Usage=D3D11_USAGE_STAGING; desc.CPUAccessFlags=D3D11_CPU_ACCESS_READ;
    com_ptr<ID3D11Texture2D> staging;
    check_hresult(dev->CreateTexture2D(&desc,nullptr,staging.put()));
    const auto pool = Direct3D11CaptureFramePool::CreateFreeThreaded(winDevice,DirectXPixelFormat::B8G8R8A8UIntNormalized,3,size);
    const auto session = pool.CreateCaptureSession(item);
    session.IsCursorCaptureEnabled(false);

    std::mutex lock;
    std::vector<Pixels> frames;
    std::exception_ptr error;
    bool accepting = true;
    const auto subscription = pool.FrameArrived([&](auto const& sender, auto const&) {
        std::scoped_lock guard(lock);
        if (!accepting || error) return;
        try {
            while (auto frame = sender.TryGetNextFrame()) {
                const auto content = frame.ContentSize();
                if (content.Width != size.Width || content.Height != size.Height)
                    throw hresult_error(E_FAIL, L"Window dimensions changed during capture");
                if (frames.size() >= 800 || (frames.size()+1)*size_t(w)*h*4 > 128*1024*1024)
                    throw hresult_error(E_OUTOFMEMORY, L"Capture exceeded bounded memory limit");
                const auto texture = frame.Surface().template as<::Windows::Graphics::DirectX::Direct3D11::IDirect3DDxgiInterfaceAccess>();
                com_ptr<ID3D11Texture2D> surface;
                check_hresult(texture->GetInterface(__uuidof(ID3D11Texture2D),surface.put_void()));
                const D3D11_BOX region{UINT(x),UINT(y),0,UINT(x+w),UINT(y+h),1};
                context->CopySubresourceRegion(staging.get(),0,0,0,0,surface.get(),0,&region);
                Pixels pixels{frame.SystemRelativeTime().count(), std::vector<BYTE>(size_t(w)*h*4)};
                D3D11_MAPPED_SUBRESOURCE mapped{};
                check_hresult(context->Map(staging.get(),0,D3D11_MAP_READ,0,&mapped));
                for (UINT row=0; row<UINT(h); ++row)
                    std::memcpy(pixels.bgra.data()+size_t(row)*w*4, static_cast<BYTE*>(mapped.pData)+size_t(row)*mapped.RowPitch,w*4);
                context->Unmap(staging.get(),0);
                frames.push_back(std::move(pixels));
            }
        } catch (...) { error=std::current_exception(); }
    });
    session.StartCapture();
    std::this_thread::sleep_for(std::chrono::milliseconds(ms));
    { std::scoped_lock guard(lock); accepting=false; }
    pool.FrameArrived(subscription);
    session.Close();
    pool.Close();
    if (error) std::rethrow_exception(error);
    if (frames.empty()) throw hresult_error(E_FAIL, L"No frames arrived; check session visibility");

    com_ptr<IWICImagingFactory> wic;
    check_hresult(CoCreateInstance(CLSID_WICImagingFactory,nullptr,CLSCTX_INPROC_SERVER,IID_PPV_ARGS(wic.put())));
    if (!fs::create_directories(out)) throw hresult_error(E_FAIL,L"Choose a fresh output directory");
    std::ofstream manifest(out/L"capture.json");
    manifest.exceptions(std::ios::failbit | std::ios::badbit);
    manifest << "{\"clock\":\"compositor-qpc-100ns\",\"pid\":" << pid << ",\"dpi\":" << GetDpiForWindow(hwnd)
             << ",\"size\":["<<size.Width<<','<<size.Height<<"],\"crop\":["<<x<<','<<y<<','<<w<<','<<h<<"],\"frames\":[";
    size_t changed=0;
    for (size_t j=0;j<frames.size();++j) {
        auto file=std::to_string(j)+".png";
        png(wic.get(),out/file,frames[j],w,h);
        if (j && frames[j].bgra!=frames[j-1].bgra) ++changed;
        manifest << (j?",":"") << "{\"qpc100ns\":"<<frames[j].time<<",\"png\":\""<<file<<"\"}";
    }
    manifest << "],\"changedFrames\":"<<changed<<"}\n";
    std::cout << frames.size() << " frames, " << changed << " changed frames\n";
    return 0;
} catch (const hresult_error& e) { std::wcerr<<e.message().c_str()<<L"\n"; return 1; }
  catch (const std::exception& e) { std::cerr<<e.what()<<"\n"; return 1; }

