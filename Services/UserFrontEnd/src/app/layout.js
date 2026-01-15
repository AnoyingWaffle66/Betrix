import './globals.css'
import { AuthWrap } from "./AuthWrap"
import Header from "./components/header"
import Footer from "./components/footer"

export const metadata = {
  title: "Neubet",
};

export default function Layout({ children }) {
  return (
    <html lang="en">
      <body className="bg-neuBlack min-h-screen flex flex-col">
        <Header />
        <main className="flex-1">
          <AuthWrap>
            {children}
          </AuthWrap>
        </main>
        <Footer />
      </body>
    </html>
  );
}
/*
export default function Layout({ children }) {
  return (
    <html lang="en">
      <body className="bg-neuBlack min-h-screen flex flex-col">
        <Header />
        <main className="flex-1">
          <AuthWrap>
            {children}
          </AuthWrap>
        </main>
        <Footer />
      </body>
    </html>
  );
}
*/
